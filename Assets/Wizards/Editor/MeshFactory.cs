using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Wizards.EditorTools
{
    /// <summary>Số ngẫu nhiên có hạt giống cố định, để map dựng lại lần nào cũng giống nhau.</summary>
    public class SeededRandom
    {
        long state;
        public SeededRandom(int seed) => state = seed;

        public float Next()
        {
            state = state * 16807 % 2147483647;
            return (state - 1) / 2147483646f;
        }
    }

    /// <summary>Tạo các mesh low-poly mà Unity không có sẵn, và ảnh nền mặt đất.</summary>
    public static class MeshFactory
    {
        public static Mesh Cube, Sphere, Cylinder, Cone, Robe, Disc, Ring, Slash, Rock, Tree, GrassBlade, FlowerHead;

        class Builder
        {
            readonly List<Vector3> vertices = new();
            readonly List<Vector3> normals = new();
            readonly List<List<int>> triangles = new() { new List<int>() };

            /// <summary>Thêm tam giác, tự đảo chiều để mặt trước quay theo hướng normal mong muốn.</summary>
            public void Add(Vector3 a, Vector3 b, Vector3 c, Vector3 na, Vector3 nb, Vector3 nc, int subMesh = 0)
            {
                while (triangles.Count <= subMesh) triangles.Add(new List<int>());
                if (Vector3.Cross(b - a, c - a).sqrMagnitude < 1e-12f) return;
                if (Vector3.Dot(Vector3.Cross(b - a, c - a), na + nb + nc) < 0f) (b, c, nb, nc) = (c, b, nc, nb);
                int start = vertices.Count;
                vertices.AddRange(new[] { a, b, c });
                normals.AddRange(new[] { na, nb, nc });
                triangles[subMesh].AddRange(new[] { start, start + 1, start + 2 });
            }

            /// <summary>Tam giác phẳng có normal hướng ra xa điểm centre.</summary>
            public Vector3 AddFlat(Vector3 a, Vector3 b, Vector3 c, Vector3 centre, int subMesh = 0)
            {
                var normal = FlatNormal(a, b, c, centre);
                Add(a, b, c, normal, normal, normal, subMesh);
                return normal;
            }

            public static Vector3 FlatNormal(Vector3 a, Vector3 b, Vector3 c, Vector3 centre)
            {
                var normal = Vector3.Cross(b - a, c - a).normalized;
                return Vector3.Dot(normal, (a + b + c) / 3f - centre) < 0f ? -normal : normal;
            }

            public void AddLathe(Vector3 origin, float bottom, float top, float height, int segments, int subMesh = 0, bool cap = true)
            {
                for (int i = 0; i < segments; i++)
                {
                    Vector3 d0 = Direction(i, segments), d1 = Direction(i + 1, segments);
                    Vector3 slope = Vector3.up * ((bottom - top) / height);
                    Vector3 n0 = (d0 + slope).normalized, n1 = (d1 + slope).normalized;
                    Vector3 up = Vector3.up * height;
                    Vector3 a = origin + d0 * bottom, b = origin + d0 * top + up, c = origin + d1 * top + up, d = origin + d1 * bottom;
                    Add(a, b, c, n0, n0, n1, subMesh);
                    Add(a, c, d, n0, n1, n1, subMesh);
                    if (cap) Add(origin + up, b, c, Vector3.up, Vector3.up, Vector3.up, subMesh);
                }
            }

            static Vector3 Direction(int index, int segments)
            {
                float angle = index / (float)segments * Mathf.PI * 2f;
                return new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
            }

            public Mesh Build()
            {
                var mesh = new Mesh { indexFormat = vertices.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
                mesh.SetVertices(vertices);
                mesh.SetNormals(normals);
                mesh.subMeshCount = triangles.Count;
                for (int i = 0; i < triangles.Count; i++) mesh.SetTriangles(triangles[i], i);
                mesh.RecalculateBounds();
                return mesh;
            }
        }

        public static void BuildAll(string folder)
        {
            Cube = Primitive(PrimitiveType.Cube);
            Sphere = Primitive(PrimitiveType.Sphere);
            Cylinder = AssetFactory.Save(Lathe(1f, 1f, 16), $"{folder}/Cylinder.asset");
            Cone = AssetFactory.Save(Lathe(1f, 0.001f, 12), $"{folder}/Cone.asset");
            Robe = AssetFactory.Save(Lathe(1f, 0.45f, 12), $"{folder}/Robe.asset");
            Disc = AssetFactory.Save(Flat(0f, 1f, 0f, Mathf.PI * 2f, 40, false), $"{folder}/Disc.asset");
            Ring = AssetFactory.Save(Flat(0.93f, 1f, 0f, Mathf.PI * 2f, 48, false), $"{folder}/Ring.asset");
            Slash = AssetFactory.Save(Flat(0.5f, 1f, -1.1f, 1.1f, 20, true), $"{folder}/Slash.asset");
            Rock = AssetFactory.Save(BuildRock(), $"{folder}/Rock.asset");
            Tree = AssetFactory.Save(BuildTree(), $"{folder}/Tree.asset");
            GrassBlade = Lathe(1f, 0.001f, 4, false);
            FlowerHead = Lathe(1f, 0.3f, 6);
        }

        static Mesh Primitive(PrimitiveType type)
        {
            var item = GameObject.CreatePrimitive(type);
            var mesh = item.GetComponent<MeshFilter>().sharedMesh;
            Object.DestroyImmediate(item);
            return mesh;
        }

        static Mesh Lathe(float bottom, float top, int segments, bool cap = true)
        {
            var builder = new Builder();
            builder.AddLathe(Vector3.zero, bottom, top, 1f, segments, 0, cap);
            return builder.Build();
        }

        /// <summary>Hình phẳng nằm trên mặt đất, hướng +Z. crescent = lưỡi liềm nhọn hai đầu.</summary>
        static Mesh Flat(float inner, float outer, float from, float to, int segments, bool crescent)
        {
            var builder = new Builder();
            Vector3 Point(float radius, float t)
            {
                float angle = Mathf.Lerp(from, to, t);
                return new Vector3(Mathf.Sin(angle) * radius, 0f, Mathf.Cos(angle) * radius);
            }
            float Inner(float t) => crescent ? Mathf.Lerp(outer, inner, Mathf.Sin(t * Mathf.PI)) : inner;

            for (int i = 0; i < segments; i++)
            {
                float t0 = i / (float)segments, t1 = (i + 1) / (float)segments;
                Vector3 a = Point(Inner(t0), t0), b = Point(outer, t0), c = Point(outer, t1), d = Point(Inner(t1), t1), up = Vector3.up;
                builder.Add(a, b, c, up, up, up);
                builder.Add(a, c, d, up, up, up);
            }
            return builder.Build();
        }

        /// <summary>Đá: khối cầu thô xô lệch. Submesh 0 là đá, submesh 1 là rêu ở mặt trên.</summary>
        static Mesh BuildRock()
        {
            const int rings = 4, sides = 7;
            var random = new SeededRandom(77);
            var points = new Vector3[rings + 1, sides];
            for (int i = 0; i <= rings; i++)
            for (int j = 0; j < sides; j++)
            {
                if ((i == 0 || i == rings) && j > 0)
                {
                    points[i, j] = points[i, 0];
                    continue;
                }
                float polar = i / (float)rings * Mathf.PI, around = j / (float)sides * Mathf.PI * 2f + i * 0.4f;
                var point = new Vector3(Mathf.Sin(polar) * Mathf.Cos(around), Mathf.Cos(polar), Mathf.Sin(polar) * Mathf.Sin(around));
                points[i, j] = Vector3.Scale(point, new Vector3(Jitter(), Jitter(), Jitter()));
            }
            float Jitter() => 0.82f + random.Next() * 0.36f;

            var builder = new Builder();
            // Giữ chỗ để mesh luôn có đủ hai submesh theo đúng thứ tự.
            for (int i = 0; i < rings; i++)
            for (int j = 0; j < sides; j++)
            {
                int next = (j + 1) % sides;
                AddFace(points[i, j], points[i + 1, j], points[i + 1, next]);
                AddFace(points[i, j], points[i + 1, next], points[i, next]);
            }
            return builder.Build();

            void AddFace(Vector3 a, Vector3 b, Vector3 c)
            {
                if (Vector3.Cross(b - a, c - a).sqrMagnitude < 1e-8f) return;
                bool mossy = Builder.FlatNormal(a, b, c, Vector3.zero).y > 0.55f;
                builder.AddFlat(a, b, c, Vector3.zero, mossy ? 1 : 0);
            }
        }

        /// <summary>Cây thông: submesh 0 là thân, submesh 1 là lá.</summary>
        static Mesh BuildTree()
        {
            var builder = new Builder();
            builder.AddLathe(Vector3.zero, 0.3f, 0.3f, 1.6f, 7);
            for (int i = 0; i < 3; i++)
                builder.AddLathe(Vector3.up * (1.1f + i * 1.15f), 1.75f - i * 0.42f, 0.001f, 1.9f, 9, 1, false);
            return builder.Build();
        }

        public static Mesh Combine(Mesh source, List<Matrix4x4> placements)
        {
            var parts = new CombineInstance[placements.Count];
            for (int i = 0; i < parts.Length; i++) parts[i] = new CombineInstance { mesh = source, transform = placements[i] };
            var mesh = new Mesh { indexFormat = IndexFormat.UInt32 };
            mesh.CombineMeshes(parts, true, true);
            mesh.RecalculateBounds();
            return mesh;
        }

        // ---------------------------------------------------------------- Mặt đất

        static float Fract(float v) => v - Mathf.Floor(v);

        static float Hash(float x, float y)
        {
            float px = Fract(x * 123.34f), py = Fract(y * 456.21f);
            float d = px * (px + 45.32f) + py * (py + 45.32f);
            return Fract((px + d) * (py + d));
        }

        static float Noise(float x, float y)
        {
            float ix = Mathf.Floor(x), iy = Mathf.Floor(y), fx = x - ix, fy = y - iy;
            fx = fx * fx * (3f - 2f * fx);
            fy = fy * fy * (3f - 2f * fy);
            return Mathf.Lerp(
                Mathf.Lerp(Hash(ix, iy), Hash(ix + 1f, iy), fx),
                Mathf.Lerp(Hash(ix, iy + 1f), Hash(ix + 1f, iy + 1f), fx), fy);
        }

        static float Fractal(float x, float y) =>
            Noise(x, y) * 0.55f + Noise(x * 2.1f + 7f, y * 2.1f + 7f) * 0.3f + Noise(x * 4.3f + 3f, y * 4.3f + 3f) * 0.15f;

        static float Smooth(float from, float to, float value)
        {
            float t = Mathf.Clamp01((value - from) / (to - from));
            return t * t * (3f - 2f * t);
        }

        static Vector3 GroundColor(float x, float y, float mapHalf)
        {
            float large = Fractal(x * 0.09f, y * 0.09f), fine = Fractal(x * 1.7f, y * 1.7f);
            var color = Vector3.Lerp(new Vector3(0.17f, 0.31f, 0.13f), new Vector3(0.36f, 0.49f, 0.19f), large * 1.1f) * (0.82f + fine * 0.38f);
            color = Vector3.Lerp(color, new Vector3(0.43f, 0.36f, 0.23f) * (0.8f + fine * 0.35f), Smooth(0.6f, 0.7f, Fractal(x * 0.16f + 20f, y * 0.16f + 20f)) * 0.8f);

            float path = Mathf.Min(Mathf.Abs(y - 7f * Mathf.Sin(x * 0.085f)), Mathf.Abs(x - 6f * Mathf.Sin(y * 0.1f + 1f)))
                         + 1.2f * (Fractal(x * 0.5f, y * 0.5f) - 0.5f);
            if (path < 3.4f)
            {
                float qx = x * 0.95f, qy = y * 0.95f, cellX = Mathf.Floor(qx), cellY = Mathf.Floor(qy), nearest = 9f, second = 9f, id = 0f;
                for (int oy = -1; oy <= 1; oy++)
                for (int ox = -1; ox <= 1; ox++)
                {
                    float gx = cellX + ox, gy = cellY + oy;
                    float dx = gx + 0.15f + 0.7f * Hash(gx, gy) - qx, dy = gy + 0.15f + 0.7f * Hash(gx + 31.7f, gy + 31.7f) - qy;
                    float distance = Mathf.Sqrt(dx * dx + dy * dy);
                    if (distance < nearest)
                    {
                        second = nearest;
                        nearest = distance;
                        id = Hash(gx + 5f, gy + 5f);
                    }
                    else if (distance < second) second = distance;
                }
                var stone = Vector3.Lerp(new Vector3(0.37f, 0.4f, 0.36f), new Vector3(0.53f, 0.54f, 0.46f), id) * (0.85f + fine * 0.25f);
                stone = Vector3.Lerp(new Vector3(0.2f, 0.27f, 0.14f), stone, Smooth(0.03f, 0.14f, second - nearest));
                if (id + 0.3f * fine >= 0.16f) color = Vector3.Lerp(color, stone, 1f - Smooth(2.5f, 3.2f, path));
            }
            float edge = Mathf.Max(Mathf.Abs(x), Mathf.Abs(y));
            return Vector3.Lerp(color, new Vector3(0.07f, 0.14f, 0.1f), Smooth(mapHalf - 0.5f, mapHalf + 5f, edge) * 0.85f);
        }

        public static Texture2D BuildGroundTexture(string path, int size, float worldSize, float mapHalf)
        {
            var pixels = new Color32[size * size];
            Parallel.For(0, size, row =>
            {
                for (int column = 0; column < size; column++)
                {
                    var color = GroundColor((column + 0.5f) / size * worldSize - worldSize * 0.5f, (row + 0.5f) / size * worldSize - worldSize * 0.5f, mapHalf);
                    pixels[row * size + column] = new Color(color.x, color.y, color.z, 1f);
                }
            });
            var texture = new Texture2D(size, size, TextureFormat.RGB24, false);
            texture.SetPixels32(pixels);
            File.WriteAllBytes(path, texture.EncodeToJPG(88));
            Object.DestroyImmediate(texture);

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.maxTextureSize = size;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.anisoLevel = 4;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
    }
}
