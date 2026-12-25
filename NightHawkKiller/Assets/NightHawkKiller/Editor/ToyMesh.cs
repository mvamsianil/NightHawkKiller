using System;
using System.Collections.Generic;
using UnityEngine;

namespace NightHawkKiller.Editor
{
    /// <summary>
    /// Builds rounded cartoon shapes from balls, limbs, bands and soft blocks. Every part has its own colour and can
    /// hang on a bone, so a whole ninja or toy is one mesh with one material.
    /// </summary>
    internal sealed class ToyMesh
    {
        private readonly float _closeness;

        /// <summary>Closeness is how near the camera comes: 1 for things in the garden, more for things held in the hand.</summary>
        public ToyMesh(float closeness = 1f) => _closeness = closeness;

        /// <summary>How many corners a circle needs to look round. Small and distant ones need few.</summary>
        private int Around(float radius) => Mathf.Clamp(Mathf.RoundToInt(6f + 22f * Mathf.Sqrt(radius * _closeness)), 7, 44);

        private readonly List<Vector3> _vertices = new List<Vector3>();
        private readonly List<Vector3> _normals = new List<Vector3>();
        private readonly List<Color> _colors = new List<Color>();
        private readonly List<Vector2> _uvs = new List<Vector2>();
        private readonly List<BoneWeight> _weights = new List<BoneWeight>();
        private readonly List<int> _triangles = new List<int>(), _pictureTriangles = new List<int>();
        private Func<Vector3, BoneWeight> _hang = _ => new BoneWeight { weight0 = 1f };

        /// <summary>The bone that the parts after this hang on.</summary>
        public ToyMesh On(int bone)
        {
            _hang = _ => new BoneWeight { boneIndex0 = bone, weight0 = 1f };
            return this;
        }

        /// <summary>Parts after this bend between bones, from the lowest to the highest.</summary>
        public ToyMesh Between(params (int bone, float height)[] joints)
        {
            _hang = p =>
            {
                for (int i = 0; i + 1 < joints.Length; i++)
                {
                    if (p.y > joints[i + 1].height && i + 2 < joints.Length) continue;
                    float t = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(joints[i].height, joints[i + 1].height, p.y));
                    return new BoneWeight { boneIndex0 = joints[i].bone, weight0 = 1f - t, boneIndex1 = joints[i + 1].bone, weight1 = t };
                }
                return new BoneWeight { boneIndex0 = joints[0].bone, weight0 = 1f };
            };
            return this;
        }

        public ToyMesh Ball(Color color, Vector3 center, Vector3 radii, Quaternion? turn = null)
        {
            float largest = Mathf.Max(radii.x, Mathf.Max(radii.y, radii.z));
            int around = Around(largest), rings = Mathf.Max(5, around * 5 / 8);
            var profile = new List<(Vector2 at, Vector2 way)>();
            for (int i = 0; i <= rings; i++)
            {
                float a = Mathf.PI * i / rings;
                var p = new Vector2(Mathf.Sin(a), -Mathf.Cos(a));
                profile.Add((p, p));
            }
            return Lathe(color, Matrix4x4.TRS(center, turn ?? Quaternion.identity, radii), profile, around);
        }

        public ToyMesh Ball(Color color, Vector3 center, float radius) => Ball(color, center, Vector3.one * radius);

        /// <summary>A round bar with soft ends. The two ends may differ in thickness.</summary>
        public ToyMesh Limb(Color color, Vector3 from, Vector3 to, float radius, float endRadius = -1f)
        {
            if (endRadius < 0f) endRadius = radius;
            float length = Vector3.Distance(from, to);
            int around = Around(Mathf.Max(radius, endRadius)), cap = Mathf.Max(2, around / 4);
            var profile = new List<(Vector2 at, Vector2 way)>();
            for (int i = 0; i <= cap; i++)
            {
                float a = Mathf.PI * 0.5f * i / cap;
                var way = new Vector2(Mathf.Sin(a), -Mathf.Cos(a));
                profile.Add((way * radius, way));
            }
            for (int i = 0; i <= cap; i++)
            {
                float a = Mathf.PI * 0.5f * i / cap;
                var way = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                profile.Add((way * endRadius + Vector2.up * length, way));
            }
            return Lathe(color, Matrix4x4.TRS(from, Quaternion.FromToRotation(Vector3.up, to - from), Vector3.one), profile, around);
        }

        /// <summary>A soft turned shape through pairs of height and radius, from the bottom to the top.</summary>
        public ToyMesh Smooth(Color color, Vector3 at, Vector3 scale, Quaternion turn, params float[] profile)
        {
            int count = profile.Length / 2;
            Vector2 Point(int i) => i < 0 ? 2f * Point(0) - Point(1) : i >= count ? 2f * Point(count - 1) - Point(count - 2) : new Vector2(profile[i * 2 + 1], profile[i * 2]);
            const int steps = 4;
            var line = new List<Vector2>();
            float widest = 0f;
            for (int i = 0; i + 1 < count; i++)
                for (int s = 0; s < steps || (s == steps && i + 2 == count); s++)
                {
                    Vector2 a = Point(i - 1), b = Point(i), c = Point(i + 1), d = Point(i + 2);
                    float t = (float)s / steps;
                    Vector2 p = 0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * (t * t) + (3f * b - a - 3f * c + d) * (t * t * t));
                    p.x = Mathf.Max(0f, p.x);
                    widest = Mathf.Max(widest, p.x);
                    line.Add(p);
                }
            var points = new List<(Vector2 at, Vector2 way)>();
            for (int i = 0; i < line.Count; i++)
            {
                Vector2 along = (line[Mathf.Min(i + 1, line.Count - 1)] - line[Mathf.Max(i - 1, 0)]).normalized;
                Vector2 way = i == 0 && line[i].x < 1e-4f ? Vector2.down : i == line.Count - 1 && line[i].x < 1e-4f ? Vector2.up : new Vector2(along.y, -along.x);
                points.Add((line[i], way));
            }
            return Lathe(color, Matrix4x4.TRS(at, turn, scale), points, Around(widest * scale.x));
        }

        /// <summary>A flat plate bent around the front of something round, such as the metal on a headband.</summary>
        public ToyMesh Plate(Color color, Vector3 center, float radiusX, float radiusZ, float halfAngle, float halfHeight, float thickness)
        {
            const int across = 15, high = 5;
            int first = _vertices.Count;
            for (int j = 0; j < high; j++)
                for (int i = 0; i < across; i++)
                {
                    // The outermost ring bends back into the cloth.
                    bool side = i == 0 || i == across - 1, end = j == 0 || j == high - 1;
                    float u = Mathf.Clamp((i - 1f) / (across - 3f), 0f, 1f) * 2f - 1f, v = Mathf.Clamp((j - 1f) / (high - 3f), 0f, 1f) * 2f - 1f;
                    float a = u * halfAngle, lift = side || end ? 0f : thickness;
                    var outward = new Vector3(Mathf.Sin(a) / radiusX, 0f, Mathf.Cos(a) / radiusZ).normalized;
                    var way = outward + (side ? new Vector3(Mathf.Cos(a), 0f, -Mathf.Sin(a)) * Mathf.Sign(u) : Vector3.zero) + (end ? Vector3.up * Mathf.Sign(v) : Vector3.zero);
                    Add(color, center + new Vector3(Mathf.Sin(a) * radiusX, v * halfHeight, Mathf.Cos(a) * radiusZ) + outward * lift, way);
                }
            Sheet(_triangles, first, high, across);
            return this;
        }

        /// <summary>A turned shape. The profile is pairs of height and radius along the given line; corners stay sharp.</summary>
        public ToyMesh Turned(Color color, Vector3 from, Vector3 along, params float[] profile)
        {
            var points = new List<(Vector2 at, Vector2 way)>();
            for (int i = 0; i + 3 < profile.Length; i += 2)
            {
                var a = new Vector2(profile[i + 1], profile[i]);
                var b = new Vector2(profile[i + 3], profile[i + 2]);
                Vector2 step = (b - a).normalized, way = new Vector2(step.y, -step.x);
                points.Add((a, way));
                points.Add((b, way));
            }
            float widest = 0f;
            foreach ((Vector2 at, _) in points) widest = Mathf.Max(widest, at.x);
            return Lathe(color, Matrix4x4.TRS(from, Quaternion.FromToRotation(Vector3.up, along), Vector3.one), points, Around(widest));
        }

        private ToyMesh Lathe(Color color, Matrix4x4 at, List<(Vector2 at, Vector2 way)> profile, int around)
        {
            Matrix4x4 normals = at.inverse.transpose;
            int first = _vertices.Count;
            foreach ((Vector2 point, Vector2 way) in profile)
                for (int s = 0; s <= around; s++)
                {
                    float a = 2f * Mathf.PI * s / around, c = Mathf.Cos(a), z = Mathf.Sin(a);
                    Add(color, at.MultiplyPoint3x4(new Vector3(point.x * c, point.y, point.x * z)), normals.MultiplyVector(new Vector3(way.x * c, way.y, way.x * z)));
                }
            Sheet(_triangles, first, profile.Count, around + 1);
            return this;
        }

        /// <summary>A soft band around something round, such as a belt.</summary>
        public ToyMesh Band(Color color, Vector3 center, float radiusX, float radiusZ, float halfHeight, float thickness, Quaternion? turn = null)
        {
            const int tube = 8;
            int around = Around(Mathf.Max(radiusX, radiusZ) + thickness);
            Quaternion q = turn ?? Quaternion.identity;
            int first = _vertices.Count;
            for (int t = 0; t <= tube; t++)
                for (int s = 0; s <= around; s++)
                {
                    float a = 2f * Mathf.PI * s / around, b = 2f * Mathf.PI * t / tube;
                    float c = Mathf.Cos(a), z = Mathf.Sin(a), outward = Mathf.Cos(b), up = Mathf.Sin(b);
                    // Squarer than a ring, so it looks like cloth.
                    float flat = Mathf.Sign(up) * Mathf.Pow(Mathf.Abs(up), 0.55f);
                    Add(color, center + q * new Vector3(c * (radiusX + thickness * outward), halfHeight * flat, z * (radiusZ + thickness * outward)),
                        q * new Vector3(c * outward, up * 0.7f, z * outward));
                }
            Sheet(_triangles, first, tube + 1, around + 1);
            return this;
        }

        /// <summary>A block with rounded edges.</summary>
        public ToyMesh Block(Color color, Vector3 center, Vector3 size, float round, Quaternion? turn = null)
        {
            Quaternion q = turn ?? Quaternion.identity;
            Vector3 half = size * 0.5f;
            round = Mathf.Min(round, Mathf.Min(half.x, Mathf.Min(half.y, half.z)));
            Vector3 core = half - Vector3.one * round;
            var steps = new[] { 0f, 0.35f, 0.7f, 1f };
            for (int face = 0; face < 6; face++)
            {
                int axis = face / 2, u = (axis + 1) % 3, v = (axis + 2) % 3, first = _vertices.Count;
                float side = face % 2 == 0 ? 1f : -1f;
                for (int i = 0; i < 8; i++)
                    for (int j = 0; j < 8; j++)
                    {
                        Vector3 p = default;
                        p[axis] = side;
                        // From one rounded edge, over the flat middle, to the other.
                        float a = i < 4 ? steps[i] - 1f : 1f - steps[7 - i], b = j < 4 ? steps[j] - 1f : 1f - steps[7 - j];
                        p[u] = a;
                        p[v] = b;
                        Vector3 way = p.normalized, point = default;
                        for (int k = 0; k < 3; k++)
                        {
                            bool high = k == axis ? side > 0f : k == u ? i >= 4 : j >= 4;
                            point[k] = (high ? core[k] : -core[k]) + way[k] * round;
                        }
                        Add(color, center + q * point, q * way);
                    }
                Sheet(_triangles, first, 8, 8);
            }
            return this;
        }

        /// <summary>A picture bent over the front of a ball. It becomes the second submesh, with its own material.</summary>
        public ToyMesh Face(Vector3 center, Vector3 radii, float middle, float halfWidth, float halfHeight)
        {
            const int across = 14, high = 8;
            int first = _vertices.Count;
            for (int j = 0; j <= high; j++)
                for (int i = 0; i <= across; i++)
                {
                    float u = (float)i / across, v = (float)j / high;
                    float x = Mathf.Sin((u * 2f - 1f) * Mathf.Asin(halfWidth / radii.x)), y = (middle + (v * 2f - 1f) * halfHeight) / radii.y;
                    float z = Mathf.Sqrt(Mathf.Max(0.02f, 1f - x * x - y * y));
                    Add(Color.white, center + Vector3.Scale(new Vector3(x, y, z), radii), new Vector3(x / radii.x, y / radii.y, z / radii.z));
                    // Seen from the front, the picture's left is at the ninja's right.
                    _uvs[_uvs.Count - 1] = new Vector2(1f - u, v);
                }
            Sheet(_pictureTriangles, first, high + 1, across + 1);
            return this;
        }

        private void Add(Color color, Vector3 position, Vector3 normal)
        {
            _vertices.Add(position);
            _normals.Add(normal.normalized);
            _colors.Add(color.linear);
            _uvs.Add(Vector2.zero);
            _weights.Add(_hang(position));
        }

        private void Sheet(List<int> into, int first, int rows, int columns)
        {
            for (int r = 0; r + 1 < rows; r++)
                for (int c = 0; c + 1 < columns; c++)
                {
                    int a = first + r * columns + c, b = a + 1, d = a + columns, e = d + 1;
                    Emit(into, a, b, e);
                    Emit(into, a, e, d);
                }
        }

        /// <summary>Whichever order makes the triangle face outwards. Triangles without an area are left out.</summary>
        private void Emit(List<int> into, int a, int b, int c)
        {
            Vector3 cross = Vector3.Cross(_vertices[b] - _vertices[a], _vertices[c] - _vertices[a]);
            if (cross.sqrMagnitude < 1e-14f) return;
            bool front = Vector3.Dot(cross, _normals[a] + _normals[b] + _normals[c]) >= 0f;
            into.Add(a);
            into.Add(front ? b : c);
            into.Add(front ? c : b);
        }

        public Mesh Build(Vector3[] joints = null)
        {
            var mesh = new Mesh();
            mesh.SetVertices(_vertices);
            mesh.SetNormals(_normals);
            mesh.SetColors(_colors);
            mesh.SetUVs(0, _uvs);
            mesh.SetUVs(1, _vertices);
            bool pictured = _pictureTriangles.Count > 0;
            mesh.subMeshCount = pictured ? 2 : 1;
            mesh.SetTriangles(_triangles, 0);
            if (pictured) mesh.SetTriangles(_pictureTriangles, 1);
            if (joints != null)
            {
                mesh.boneWeights = _weights.ToArray();
                var binds = new Matrix4x4[joints.Length];
                for (int i = 0; i < binds.Length; i++) binds[i] = Matrix4x4.Translate(-joints[i]);
                mesh.bindposes = binds;
            }
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
