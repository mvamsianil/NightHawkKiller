using System.Collections.Generic;
using UnityEngine;

namespace NightHawkKiller.Editor
{
    /// <summary>Sculpts a skinned figure from smooth tubes and ellipsoids, each attached to one bone.</summary>
    internal sealed class FigureMesh
    {
        /// <summary>One horizontal slice: height, centre and half-widths, in metres in the bone's space.</summary>
        public readonly struct Ring
        {
            public readonly float Y, X, Z, Rx, Rz;
            public Ring(float y, float rx, float rz, float z = 0f, float x = 0f) { Y = y; Rx = rx; Rz = rz; Z = z; X = x; }
        }

        private const int Cells = 4;

        private readonly Transform _root;
        private readonly List<Transform> _bones;
        private readonly List<Vector3> _vertices = new List<Vector3>();
        private readonly List<Vector3> _normals = new List<Vector3>();
        private readonly List<Vector2> _uvs = new List<Vector2>();
        private readonly List<BoneWeight> _weights = new List<BoneWeight>();
        private readonly List<int> _triangles = new List<int>();

        public FigureMesh(Transform root, IEnumerable<Transform> bones)
        {
            _root = root;
            _bones = new List<Transform>(bones);
        }

        /// <summary>
        /// A tube through the rings, listed from bottom to top. Squareness 2 is an ellipse and higher values
        /// are boxier. An arc below 360 covers only the front.
        /// </summary>
        public void Tube(Transform bone, int cell, Ring[] rings, int sides = 14, float squareness = 2f, float arc = 360f,
            Vector3 at = default, Vector3 turn = default)
        {
            Matrix4x4 place = _root.worldToLocalMatrix * bone.localToWorldMatrix * Matrix4x4.TRS(at, Quaternion.Euler(turn), Vector3.one);
            int first = _vertices.Count, across = sides + 1;
            var normals = new Vector3[rings.Length * across];
            for (int r = 0; r < rings.Length; r++)
            for (int i = 0; i < across; i++)
            {
                float angle = (-0.5f + i / (float)sides) * arc * Mathf.Deg2Rad;
                float x = Bulge(Mathf.Sin(angle), squareness), z = Bulge(Mathf.Cos(angle), squareness);
                Ring ring = rings[r];
                _vertices.Add(place.MultiplyPoint3x4(new Vector3(ring.X + x * ring.Rx, ring.Y, ring.Z + z * ring.Rz)));
                float u = Mathf.PingPong(i / (float)sides * 2f, 1f), v = r / (float)(rings.Length - 1);
                _uvs.Add(Uv(cell, u, v));
                _weights.Add(new BoneWeight { boneIndex0 = _bones.IndexOf(bone), weight0 = 1f });
            }
            for (int r = 0; r + 1 < rings.Length; r++)
            for (int i = 0; i < sides; i++)
            {
                int a = r * across + i, b = a + 1, c = a + across, d = c + 1;
                Triangle(first, a, b, d, normals);
                Triangle(first, a, d, c, normals);
            }
            for (int r = 0; r < rings.Length && arc >= 360f; r++)
            {
                int start = r * across, end = start + sides; // The seam must shade as one surface.
                normals[start] = normals[end] = normals[start] + normals[end];
            }
            foreach (Vector3 normal in normals) _normals.Add(normal.normalized);
        }

        private static float Bulge(float value, float squareness) => Mathf.Sign(value) * Mathf.Pow(Mathf.Abs(value), 2f / squareness);

        private void Triangle(int first, int a, int b, int c, Vector3[] normals)
        {
            Vector3 face = Vector3.Cross(_vertices[first + b] - _vertices[first + a], _vertices[first + c] - _vertices[first + a]);
            normals[a] += face;
            normals[b] += face;
            normals[c] += face;
            _triangles.Add(first + a);
            _triangles.Add(first + b);
            _triangles.Add(first + c);
        }

        public void Ellipsoid(Transform bone, int cell, Vector3 center, Vector3 radii, Vector3 turn = default, int sides = 10)
        {
            const int steps = 7;
            var rings = new Ring[steps + 1];
            for (int i = 0; i <= steps; i++)
            {
                float angle = Mathf.PI * (i / (float)steps - 0.5f), wide = Mathf.Max(0.02f, Mathf.Cos(angle));
                rings[i] = new Ring(Mathf.Sin(angle) * radii.y, radii.x * wide, radii.z * wide);
            }
            Tube(bone, cell, rings, sides, 2f, 360f, center, turn);
        }

        public void Block(Transform bone, int cell, Vector3 center, Vector3 size, Vector3 turn = default)
        {
            GameObject source = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Mesh cube = source.GetComponent<MeshFilter>().sharedMesh;
            Object.DestroyImmediate(source);
            Matrix4x4 place = _root.worldToLocalMatrix * bone.localToWorldMatrix * Matrix4x4.TRS(center, Quaternion.Euler(turn), size);
            Matrix4x4 direction = place.inverse.transpose;
            int first = _vertices.Count;
            foreach (Vector3 v in cube.vertices) _vertices.Add(place.MultiplyPoint3x4(v));
            foreach (Vector3 n in cube.normals) _normals.Add(direction.MultiplyVector(n).normalized);
            foreach (Vector2 uv in cube.uv)
            {
                _uvs.Add(Uv(cell, uv.x, uv.y));
                _weights.Add(new BoneWeight { boneIndex0 = _bones.IndexOf(bone), weight0 = 1f });
            }
            foreach (int t in cube.triangles) _triangles.Add(first + t);
        }

        /// <summary>Stays well inside the cell, so neighbouring colours never bleed in at a distance.</summary>
        private static Vector2 Uv(int cell, float u, float v) =>
            new Vector2((cell % Cells + 0.12f + u * 0.76f) / Cells, (cell / Cells + 0.12f + v * 0.76f) / Cells);

        public Mesh ToMesh(string name)
        {
            var bind = new Matrix4x4[_bones.Count];
            for (int i = 0; i < bind.Length; i++) bind[i] = _bones[i].worldToLocalMatrix * _root.localToWorldMatrix;
            var mesh = new Mesh { name = name };
            mesh.SetVertices(_vertices);
            mesh.SetNormals(_normals);
            mesh.SetUVs(0, _uvs);
            mesh.SetTriangles(_triangles, 0);
            mesh.boneWeights = _weights.ToArray();
            mesh.bindposes = bind;
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
