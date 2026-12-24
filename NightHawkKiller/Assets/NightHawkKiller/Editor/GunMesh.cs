using System.Collections.Generic;
using UnityEngine;

namespace NightHawkKiller.Editor
{
    /// <summary>
    /// Builds gun parts from side views, as a gunsmith's drawing would: x is the width, y is up and z runs to the muzzle.
    /// Each surface kind is a submesh, so a part needs one renderer.
    /// </summary>
    internal sealed class GunMesh
    {
        public const int Metal = 0, Grip = 1, Wood = 2, Steel = 3, Dot = 4, Kinds = 5;

        private readonly List<Vector3> _vertices = new List<Vector3>();
        private readonly List<Vector3> _normals = new List<Vector3>();
        private readonly List<Vector2> _uvs = new List<Vector2>();
        private readonly List<int>[] _triangles = new List<int>[Kinds];

        public GunMesh() { for (int i = 0; i < Kinds; i++) _triangles[i] = new List<int>(); }

        /// <summary>A plate cut to a side view given as z, y pairs, with chamfered edges.</summary>
        public GunMesh Plate(int kind, float width, float bevel, params float[] outline) => PlateAt(kind, 0f, width, bevel, outline);

        public GunMesh PlateAt(int kind, float x, float width, float bevel, params float[] outline)
        {
            var points = new List<Vector2>();
            for (int i = 0; i < outline.Length; i += 2) points.Add(new Vector2(outline[i], outline[i + 1]));
            if (Area(points) < 0f) points.Reverse();
            int n = points.Count;
            var inner = new Vector2[n];
            for (int i = 0; i < n; i++)
            {
                Vector2 a = (points[i] - points[(i + n - 1) % n]).normalized, b = (points[(i + 1) % n] - points[i]).normalized;
                Vector2 inward = new Vector2(-a.y, a.x) + new Vector2(-b.y, b.x);
                inner[i] = points[i] + inward.normalized * Mathf.Min(bevel / Mathf.Max(0.4f, inward.magnitude * 0.5f), bevel * 2f);
            }
            float half = width * 0.5f;
            List<int> cut = Cut(points);
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 At(Vector2 p, float w) => new Vector3(x + side * w, p.y, p.x);
                for (int i = 0; i < cut.Count; i += 3)
                    Triangle(kind, At(inner[cut[i]], half), At(inner[cut[i + 1]], half), At(inner[cut[i + 2]], half), Vector3.right * side);
                for (int i = 0; i < n; i++)
                {
                    int j = (i + 1) % n;
                    Vector2 edge = (points[j] - points[i]).normalized;
                    var outward = new Vector3(0f, -edge.x, edge.y);
                    if (bevel > 0f)
                        Quad(kind, At(points[i], half - bevel), At(points[j], half - bevel), At(inner[j], half), At(inner[i], half), (outward + Vector3.right * side).normalized);
                    if (side > 0)
                        Quad(kind, At(points[i], half - bevel), At(points[j], half - bevel), new Vector3(x - half + bevel, points[j].y, points[j].x),
                            new Vector3(x - half + bevel, points[i].y, points[i].x), outward);
                }
            }
            return this;
        }

        public GunMesh Block(int kind, float x, float y, float z, float width, float height, float length, float bevel = 0f) =>
            PlateAt(kind, x, width, bevel, z - length / 2, y - height / 2, z + length / 2, y - height / 2, z + length / 2, y + height / 2, z - length / 2, y + height / 2);

        /// <summary>A bent bar of even thickness, such as a trigger guard.</summary>
        public GunMesh Bar(int kind, float width, float thickness, params float[] path)
        {
            for (int i = 0; i + 3 < path.Length; i += 2)
            {
                var a = new Vector2(path[i], path[i + 1]);
                var b = new Vector2(path[i + 2], path[i + 3]);
                Vector2 along = (b - a).normalized * thickness * 0.5f, side = new Vector2(-along.y, along.x);
                a -= along * 0.6f;
                b += along * 0.6f;
                Plate(kind, width, 0f, a.x - side.x, a.y - side.y, b.x - side.x, b.y - side.y, b.x + side.x, b.y + side.y, a.x + side.x, a.y + side.y);
            }
            return this;
        }

        /// <summary>A round part along the barrel. The two radii may differ, and the front may have a bore.</summary>
        public GunMesh Tube(int kind, float y, float from, float to, float radius, float endRadius = 0f, float bore = 0f, float x = 0f)
        {
            if (endRadius <= 0f) endRadius = radius;
            Turn(kind, new Vector3(x, y, from), Vector3.forward, to - from, radius, endRadius);
            var front = new Vector3(x, y, to);
            Disc(kind, new Vector3(x, y, from), Vector3.back, 0f, radius);
            Disc(kind, front, Vector3.forward, bore, endRadius);
            if (bore > 0f) Disc(Grip, front + Vector3.back * 0.004f, Vector3.forward, 0f, bore);
            return this;
        }

        /// <summary>A round part across the gun, such as a pin, a knob or a bolt handle.</summary>
        public GunMesh Pin(int kind, float x, float y, float z, float length, float radius)
        {
            var start = new Vector3(x - length / 2, y, z);
            Turn(kind, start, Vector3.right, length, radius, radius);
            Disc(kind, start, Vector3.left, 0f, radius);
            Disc(kind, start + Vector3.right * length, Vector3.right, 0f, radius);
            return this;
        }

        private const int Sides = 18;

        private void Turn(int kind, Vector3 start, Vector3 axis, float length, float radius, float endRadius)
        {
            (Vector3 u, Vector3 v) = Around(axis);
            for (int i = 0; i < Sides; i++)
            {
                Vector3 a = Way(i, u, v), b = Way(i + 1, u, v), end = start + axis * length;
                int first = _vertices.Count;
                Add(start + a * radius, a); Add(end + a * endRadius, a); Add(end + b * endRadius, b); Add(start + b * radius, b);
                Emit(kind, first, first + 1, first + 2, a + b);
                Emit(kind, first, first + 2, first + 3, a + b);
            }
        }

        private void Disc(int kind, Vector3 center, Vector3 facing, float inner, float outer)
        {
            (Vector3 u, Vector3 v) = Around(facing);
            for (int i = 0; i < Sides; i++)
            {
                Vector3 a = Way(i, u, v), b = Way(i + 1, u, v);
                Quad(kind, center + a * inner, center + a * outer, center + b * outer, center + b * inner, facing);
            }
        }

        private static (Vector3, Vector3) Around(Vector3 axis) => Mathf.Abs(axis.x) > 0.5f ? (Vector3.up, Vector3.forward) : (Vector3.right, Vector3.up);

        private static Vector3 Way(int i, Vector3 u, Vector3 v)
        {
            float angle = i * 2f * Mathf.PI / Sides;
            return u * Mathf.Cos(angle) + v * Mathf.Sin(angle);
        }

        private void Quad(int kind, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal)
        {
            Triangle(kind, a, b, c, normal);
            Triangle(kind, a, c, d, normal);
        }

        private void Triangle(int kind, Vector3 a, Vector3 b, Vector3 c, Vector3 normal)
        {
            int first = _vertices.Count;
            Add(a, normal); Add(b, normal); Add(c, normal);
            Emit(kind, first, first + 1, first + 2, normal);
        }

        private void Add(Vector3 position, Vector3 normal)
        {
            _vertices.Add(position);
            _normals.Add(normal);
            _uvs.Add(new Vector2(position.z, position.y + position.x) * 4f); // The grain runs along the gun.
        }

        /// <summary>Whichever order makes the triangle face along its normal.</summary>
        private void Emit(int kind, int a, int b, int c, Vector3 normal)
        {
            bool front = Vector3.Dot(Vector3.Cross(_vertices[b] - _vertices[a], _vertices[c] - _vertices[a]), normal) >= 0f;
            _triangles[kind].Add(a);
            _triangles[kind].Add(front ? b : c);
            _triangles[kind].Add(front ? c : b);
        }

        private static float Area(List<Vector2> p)
        {
            float sum = 0f;
            for (int i = 0; i < p.Count; i++) sum += Cross(p[i], p[(i + 1) % p.Count]);
            return sum;
        }

        private static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;

        /// <summary>Cuts an outline into triangles, one corner at a time.</summary>
        private static List<int> Cut(List<Vector2> p)
        {
            var left = new List<int>();
            for (int i = 0; i < p.Count; i++) left.Add(i);
            var result = new List<int>();
            while (left.Count > 2)
            {
                bool found = false;
                for (int i = 0; i < left.Count && !found; i++)
                {
                    int a = left[(i + left.Count - 1) % left.Count], b = left[i], c = left[(i + 1) % left.Count];
                    if (Cross(p[b] - p[a], p[c] - p[b]) <= 1e-12f) continue;
                    found = left.TrueForAll(k => k == a || k == b || k == c
                        || Cross(p[b] - p[a], p[k] - p[a]) < 0f || Cross(p[c] - p[b], p[k] - p[b]) < 0f || Cross(p[a] - p[c], p[k] - p[c]) < 0f);
                    if (!found) continue;
                    result.AddRange(new[] { a, b, c });
                    left.RemoveAt(i);
                }
                if (!found) break; // Only slivers with no area are left.
            }
            return result;
        }

        /// <summary>The finished mesh, and which material each of its submeshes needs.</summary>
        public (Mesh mesh, List<int> kinds) Build(string name)
        {
            var mesh = new Mesh { name = name };
            mesh.SetVertices(_vertices);
            mesh.SetNormals(_normals);
            mesh.SetUVs(0, _uvs);
            var kinds = new List<int>();
            for (int i = 0; i < Kinds; i++) if (_triangles[i].Count > 0) kinds.Add(i);
            mesh.subMeshCount = kinds.Count;
            for (int i = 0; i < kinds.Count; i++) mesh.SetTriangles(_triangles[kinds[i]], i);
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
            return (mesh, kinds);
        }
    }
}
