using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace NightHawkKiller.World
{
    /// <summary>Collects boxes and ready-made shapes into one mesh. Texture coordinates follow world metres, so surfaces line up across boxes.</summary>
    public sealed class MeshBatch
    {
        private readonly List<Vector3> _vertices = new List<Vector3>();
        private readonly List<Vector3> _normals = new List<Vector3>();
        private readonly List<Vector4> _tangents = new List<Vector4>();
        private readonly List<Vector2> _uvs = new List<Vector2>();
        private readonly List<Color> _colors = new List<Color>();
        private readonly List<int> _triangles = new List<int>();

        /// <summary>Copies a painted shape into the mesh.</summary>
        public void Shape(Mesh shape, Matrix4x4 at)
        {
            int first = _vertices.Count;
            Vector3[] vertices = shape.vertices, normals = shape.normals;
            _colors.AddRange(shape.colors);
            for (int i = 0; i < vertices.Length; i++)
            {
                _vertices.Add(at.MultiplyPoint3x4(vertices[i]));
                _normals.Add(at.MultiplyVector(normals[i]).normalized);
                _tangents.Add(new Vector4(1f, 0f, 0f, -1f));
                _uvs.Add(Vector2.zero);
            }
            foreach (int index in shape.triangles) _triangles.Add(first + index);
        }

        /// <summary>A painted box. Only for materials that use the colours of the mesh.</summary>
        public void Block(Color color, Vector3 center, Vector3 size, Quaternion? turn = null)
        {
            Quaternion q = turn ?? Quaternion.identity;
            for (int face = 0; face < 6; face++)
            {
                Vector3 normal = default, right = default, up = default;
                int axis = face / 2;
                normal[axis] = face % 2 == 0 ? 1f : -1f;
                up[axis == 1 ? 2 : 1] = 1f;
                right = Vector3.Cross(up, -normal);
                Sheet(color, center + q * Vector3.Scale(normal - right - up, size * 0.5f), center + q * Vector3.Scale(normal + right - up, size * 0.5f),
                    center + q * Vector3.Scale(normal + right + up, size * 0.5f), center + q * Vector3.Scale(normal - right + up, size * 0.5f));
            }
        }

        /// <summary>A painted flat piece with four corners, seen from the side where they run left below, right below, right above, left above.</summary>
        public void Sheet(Color color, Vector3 a, Vector3 b, Vector3 c, Vector3 d, bool bothSides = false)
        {
            int first = _vertices.Count;
            Vector3 normal = Vector3.Cross(d - a, b - a).normalized;
            if (normal == Vector3.zero) normal = Vector3.Cross(c - a, b - a).normalized;
            Color paint = color.linear;
            foreach (Vector3 corner in new[] { a, b, c, d })
            {
                _vertices.Add(corner);
                _normals.Add(normal);
                _tangents.Add(new Vector4(1f, 0f, 0f, -1f));
                _uvs.Add(Vector2.zero);
                _colors.Add(paint);
            }
            Triangles(first);
            if (bothSides) Sheet(color, b, a, d, c);
        }

        /// <summary>One side of a roof, between its lower edge from a to b and its upper edge from d to c. The picture runs up the slope.</summary>
        public void Slope(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            int first = _vertices.Count;
            Vector3 across = (b - a).normalized, normal = Vector3.Cross(d - a, b - a).normalized, up = Vector3.Cross(across, normal);
            float start = Vector3.Dot(a, across);
            foreach (Vector3 corner in new[] { a, b, c, d })
            {
                _vertices.Add(corner);
                _normals.Add(normal);
                _tangents.Add(new Vector4(across.x, across.y, across.z, -1f));
                _uvs.Add(new Vector2(start + Vector3.Dot(corner - a, across), Mathf.Abs(Vector3.Dot(corner - a, up))));
            }
            Triangles(first);
        }

        /// <summary>A rough surface through rows of points, from below upwards. In each row they run to the right, seen from outside.</summary>
        public void Rough(Vector3[,] points)
        {
            int rows = points.GetLength(0), columns = points.GetLength(1), first = _vertices.Count;
            var along = new float[columns];
            float up = 0f;
            for (int r = 0; r < rows; r++)
            {
                if (r > 0) up += Vector3.Distance(points[r - 1, columns / 2], points[r, columns / 2]);
                for (int c = 0; c < columns; c++)
                {
                    if (r == 0 && c > 0) along[c] = along[c - 1] + Vector3.Distance(points[0, c - 1], points[0, c]);
                    Vector3 right = points[r, Mathf.Min(c + 1, columns - 1)] - points[r, Mathf.Max(c - 1, 0)], rise = points[Mathf.Min(r + 1, rows - 1), c] - points[Mathf.Max(r - 1, 0), c];
                    if (right.sqrMagnitude < 1e-6f) right = points[0, Mathf.Min(c + 1, columns - 1)] - points[0, Mathf.Max(c - 1, 0)];
                    right.Normalize();
                    _vertices.Add(points[r, c]);
                    _normals.Add(Vector3.Cross(rise, right).normalized);
                    _tangents.Add(new Vector4(right.x, right.y, right.z, -1f));
                    _uvs.Add(new Vector2(along[c], up));
                }
            }
            for (int r = 0; r + 1 < rows; r++)
                for (int c = 0; c + 1 < columns; c++)
                {
                    int a = first + r * columns + c, d = a + columns;
                    _triangles.Add(a); _triangles.Add(d); _triangles.Add(d + 1);
                    _triangles.Add(a); _triangles.Add(d + 1); _triangles.Add(a + 1);
                }
        }

        private static readonly float[] Bend = { 0f, 0.35f, 0.7f, 1f };

        /// <summary>A ball whose texture is measured in metres, as on the boxes.</summary>
        public void Ball(Vector3 center, float radius)
        {
            const int around = 14, rings = 9;
            int first = _vertices.Count;
            for (int r = 0; r <= rings; r++)
                for (int s = 0; s <= around; s++)
                {
                    float down = Mathf.PI * r / rings, turn = 2f * Mathf.PI * s / around;
                    var way = new Vector3(Mathf.Sin(down) * Mathf.Cos(turn), Mathf.Cos(down), Mathf.Sin(down) * Mathf.Sin(turn));
                    _vertices.Add(center + way * radius);
                    _normals.Add(way);
                    _tangents.Add(new Vector4(1f, 0f, 0f, -1f));
                    _uvs.Add(new Vector2(turn * radius, -down * radius));
                }
            for (int r = 0; r < rings; r++)
                for (int s = 0; s < around; s++)
                {
                    int a = first + r * (around + 1) + s, b = a + around + 1;
                    _triangles.Add(a); _triangles.Add(a + 1); _triangles.Add(b + 1);
                    _triangles.Add(a); _triangles.Add(b + 1); _triangles.Add(b);
                }
        }

        private static readonly float[] Turns = { -45f, -20f, 0f, 0f, 20f, 45f };

        /// <summary>The four sides of a hedge with soft upright edges. Its top is made separately, and nobody sees its underside.</summary>
        public void Sides(Vector3 foot, Vector3 along, Vector3 outward, float length, float thickness, float height, float round)
        {
            for (int face = 0; face < 4; face++)
            {
                Vector3 way = (face % 2 == 0 ? outward : along) * (face < 2 ? 1f : -1f), right = Vector3.Cross(Vector3.up, -way), axis = face % 2 == 0 ? along : outward;
                float half = (face % 2 == 0 ? length : thickness) * 0.5f - round, deep = (face % 2 == 0 ? thickness : length) * 0.5f - round;
                int first = _vertices.Count;
                for (int c = 0; c < Turns.Length; c++)
                {
                    float turn = Turns[c] * Mathf.Deg2Rad;
                    Vector3 normal = way * Mathf.Cos(turn) + right * Mathf.Sin(turn), at = foot + right * (c < 3 ? -half : half) + way * deep + normal * round;
                    for (int up = 0; up < 2; up++)
                    {
                        _vertices.Add(at + Vector3.up * (up * height));
                        _normals.Add(normal);
                        _tangents.Add(new Vector4(axis.x, axis.y, axis.z, -1f));
                        _uvs.Add(new Vector2(Vector3.Dot(at, axis), foot.y + up * height));
                    }
                }
                for (int c = 0; c + 1 < Turns.Length; c++)
                {
                    int a = first + c * 2;
                    _triangles.Add(a); _triangles.Add(a + 1); _triangles.Add(a + 3);
                    _triangles.Add(a); _triangles.Add(a + 3); _triangles.Add(a + 2);
                }
            }
        }

        /// <summary>A box with soft edges, without its underside.</summary>
        public void RoundBox(Vector3 center, Vector3 size, float round)
        {
            Vector3 core = size * 0.5f - Vector3.one * round;
            for (int face = 0; face < 6; face++)
            {
                if (face == 3) continue;
                int axis = face / 2, u = (axis + 1) % 3, v = (axis + 2) % 3, first = _vertices.Count;
                float side = face % 2 == 0 ? 1f : -1f;
                // Textures run along the ground on the sides, and flat on top.
                int across = axis == 0 ? 2 : 0, along = axis == 1 ? 2 : 1;
                for (int i = 0; i < 8; i++)
                    for (int j = 0; j < 8; j++)
                    {
                        Vector3 way = default, point = default;
                        way[axis] = side;
                        way[u] = i < 4 ? Bend[i] - 1f : 1f - Bend[7 - i];
                        way[v] = j < 4 ? Bend[j] - 1f : 1f - Bend[7 - j];
                        way.Normalize();
                        for (int k = 0; k < 3; k++)
                        {
                            bool high = k == axis ? side > 0f : k == u ? i >= 4 : j >= 4;
                            point[k] = center[k] + (high ? core[k] : -core[k]) + way[k] * round;
                        }
                        _vertices.Add(point);
                        _normals.Add(way);
                        _tangents.Add(new Vector4(1f, 0f, 0f, -1f));
                        _uvs.Add(new Vector2(point[across], point[along]));
                    }
                for (int i = 0; i < 7; i++)
                    for (int j = 0; j < 7; j++)
                    {
                        int a = first + i * 8 + j, b = a + 8;
                        if (side > 0f) Quad(a, b, b + 1, a + 1);
                        else Quad(a, a + 1, b + 1, b);
                    }
            }

            void Quad(int a, int b, int c, int d)
            {
                _triangles.Add(a); _triangles.Add(b); _triangles.Add(c);
                _triangles.Add(a); _triangles.Add(c); _triangles.Add(d);
            }
        }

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

        public void Ground(Vector3 center, float width, float depth) =>
            Face(center, Vector3.right * width * 0.5f, Vector3.forward * depth * 0.5f);

        /// <summary>A low row of stones between two points, seen from the side it faces. The picture has the front of the stones below and their tops above.</summary>
        public void Kerb(Vector3 from, Vector3 to, Vector3 outward, float width, float height)
        {
            Vector3 right = Vector3.Cross(outward, Vector3.up), middle = (from + to) * 0.5f;
            float length = Vector3.Distance(from, to), start = Vector3.Dot(middle, right) - length * 0.5f;
            Picture(middle + outward * width + Vector3.up * (height * 0.5f), right * length, Vector3.up * height, outward, new Rect(start, 0.02f, length, 0.36f));
            Picture(middle + outward * (width * 0.5f) + Vector3.up * height, right * length, outward * -width, Vector3.up, new Rect(start, 0.42f, length, 0.56f));
        }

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

        /// <summary>A soft round light, or with a height a beam that rises from the point. Only for the material of lights.</summary>
        public void Light(Vector3 at, float radius, Color color, float height = 0f)
        {
            int first = _vertices.Count;
            Color light = color.linear;
            for (int i = 0; i < 4; i++)
            {
                bool far = i == 1 || i == 2, high = i >= 2;
                _vertices.Add(at + Vector3.up * (high ? height : 0f));
                _normals.Add(Vector3.up);
                _tangents.Add(new Vector4(radius, height, 0f, 1f));
                _uvs.Add(new Vector2(far ? 1f : -1f, high ? 1f : height > 0f ? 0f : -1f));
                _colors.Add(light);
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

        /// <summary>Only a mesh that is saved to a file needs to stay readable. The others then take half the memory.</summary>
        public Mesh ToMesh(string name, bool readable = false)
        {
            var mesh = new Mesh { name = name };
            if (_vertices.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(_vertices);
            mesh.SetNormals(_normals);
            mesh.SetTangents(_tangents);
            mesh.SetUVs(0, _uvs);
            if (_colors.Count == _vertices.Count) mesh.SetColors(_colors);
            mesh.SetTriangles(_triangles, 0);
            mesh.UploadMeshData(!readable);
            return mesh;
        }
    }
}
