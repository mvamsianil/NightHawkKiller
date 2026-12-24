using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace NightHawkKiller.World
{
    /// <summary>Collects boxes into one mesh. Texture coordinates follow world metres, so surfaces line up across boxes.</summary>
    internal sealed class MeshBatch
    {
        private readonly List<Vector3> _vertices = new List<Vector3>();
        private readonly List<Vector3> _normals = new List<Vector3>();
        private readonly List<Vector4> _tangents = new List<Vector4>();
        private readonly List<Vector2> _uvs = new List<Vector2>();
        private readonly List<int> _triangles = new List<int>();

        /// <summary>Adds a box without its underside, unless it hangs above eye level.</summary>
        public void Box(Vector3 center, Vector3 size)
        {
            Vector3 h = size * 0.5f;
            Face(center + Vector3.up * h.y, Vector3.right * h.x, Vector3.forward * h.z);
            Face(center + Vector3.back * h.z, Vector3.right * h.x, Vector3.up * h.y);
            Face(center + Vector3.forward * h.z, Vector3.left * h.x, Vector3.up * h.y);
            Face(center + Vector3.right * h.x, Vector3.forward * h.z, Vector3.up * h.y);
            Face(center + Vector3.left * h.x, Vector3.back * h.z, Vector3.up * h.y);
            if (center.y - h.y > 1.6f) Face(center + Vector3.down * h.y, Vector3.left * h.x, Vector3.forward * h.z);
        }

        public void Floor(Vector3 center, float size) =>
            Face(center, Vector3.right * size * 0.5f, Vector3.forward * size * 0.5f);

        /// <summary>A flat surface seen from below.</summary>
        public void Ceiling(Vector3 center, float width, float depth) =>
            Face(center, Vector3.left * width * 0.5f, Vector3.forward * depth * 0.5f);

        /// <summary>A picture on a rectangle. Lighting treats it as facing the given way, whatever its real angle.</summary>
        public void Picture(Vector3 center, Vector3 right, Vector3 up, Vector3 facing, Rect part)
        {
            int first = _vertices.Count;
            Vector3 across = right.normalized;
            for (int i = 0; i < 4; i++)
            {
                bool far = i == 1 || i == 2, high = i >= 2;
                _vertices.Add(center + right * (far ? 0.5f : -0.5f) + up * (high ? 0.5f : -0.5f));
                _normals.Add(facing);
                _tangents.Add(new Vector4(across.x, across.y, across.z, -1f));
                _uvs.Add(new Vector2(far ? part.xMax : part.xMin, high ? part.yMax : part.yMin));
            }
            Triangles(first);
        }

        private void Face(Vector3 center, Vector3 right, Vector3 up)
        {
            int first = _vertices.Count;
            Vector3 across = right.normalized, along = up.normalized;
            Vector3 normal = Vector3.Cross(along, across);
            for (int i = 0; i < 4; i++)
            {
                Vector3 point = center + right * (i == 1 || i == 2 ? 1f : -1f) + up * (i >= 2 ? 1f : -1f);
                _vertices.Add(point);
                _normals.Add(normal);
                _tangents.Add(new Vector4(across.x, across.y, across.z, -1f));
                _uvs.Add(new Vector2(Vector3.Dot(point, across), Vector3.Dot(point, along)));
            }
            Triangles(first);
        }

        private void Triangles(int first)
        {
            _triangles.Add(first); _triangles.Add(first + 3); _triangles.Add(first + 2);
            _triangles.Add(first); _triangles.Add(first + 2); _triangles.Add(first + 1);
        }

        public Mesh ToMesh(string name)
        {
            var mesh = new Mesh { name = name };
            if (_vertices.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(_vertices);
            mesh.SetNormals(_normals);
            mesh.SetTangents(_tangents);
            mesh.SetUVs(0, _uvs);
            mesh.SetTriangles(_triangles, 0);
            mesh.UploadMeshData(true);
            return mesh;
        }
    }
}
