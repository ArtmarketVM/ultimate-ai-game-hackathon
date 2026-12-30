using System.Collections.Generic;
using UnityEngine;

namespace RocketRescue.World
{
    public static class AlienEnvironmentBuilder
    {
        static readonly Dictionary<Color32, Material> Materials = new();
        static readonly Color[] GroundColors =
        {
            new(0.18f, 0.30f, 0.31f), new(0.22f, 0.34f, 0.34f),
            new(0.27f, 0.30f, 0.38f), new(0.32f, 0.28f, 0.39f)
        };

        public static void Build()
        {
            Random.State previous = Random.state;
            Random.InitState(723);
            CreateGround();
            CreateRocks();
            CreateFlora();
            CreateCrystals();
            CreateLandmarks();
            CreateSkyLandmarks();
            Random.state = previous;
        }

        static void CreateGround()
        {
            const int cells = 20;
            const float size = 50f;
            List<Vector3> vertices = new();
            List<Vector3> normals = new();
            List<int>[] triangles = { new(), new(), new(), new() };
            for (int z = 0; z < cells; z++)
            for (int x = 0; x < cells; x++)
            {
                float x0 = -size * 0.5f + x * size / cells;
                float x1 = -size * 0.5f + (x + 1) * size / cells;
                float z0 = -size * 0.5f + z * size / cells;
                float z1 = -size * 0.5f + (z + 1) * size / cells;
                float y = 0.015f + Random.Range(-0.025f, 0.025f);
                AddTriangle(vertices, normals, triangles[Random.Range(0, 4)],
                    new Vector3(x0, y, z0), new Vector3(x0, y, z1), new Vector3(x1, y, z1));
                AddTriangle(vertices, normals, triangles[Random.Range(0, 4)],
                    new Vector3(x0, y, z0), new Vector3(x1, y, z1), new Vector3(x1, y, z0));
            }

            Mesh mesh = new() { name = "Faceted Alien Ground" };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.subMeshCount = triangles.Length;
            for (int i = 0; i < triangles.Length; i++) mesh.SetTriangles(triangles[i], i);
            GameObject ground = new("Low Poly Ground Surface");
            ground.AddComponent<MeshFilter>().sharedMesh = mesh;
            ground.AddComponent<MeshRenderer>().sharedMaterials = System.Array.ConvertAll(GroundColors, MaterialFor);
        }

        static void CreateRocks()
        {
            Mesh rockMesh = CreateOctahedron("Alien Rock");
            Color[] colors = { new(0.31f, 0.34f, 0.43f), new(0.42f, 0.38f, 0.49f), new(0.28f, 0.39f, 0.41f) };
            for (int i = 0; i < 46; i++)
            {
                Vector3 position = RandomPosition(6f, 24f);
                float scale = Random.Range(0.25f, 1.25f);
                CreateMeshObject("Faceted Rock", rockMesh, position + Vector3.up * scale * 0.32f,
                    new Vector3(scale, scale * Random.Range(0.45f, 0.75f), scale), colors[i % colors.Length],
                    Quaternion.Euler(Random.Range(0f, 35f), Random.Range(0f, 360f), Random.Range(0f, 35f)));
            }

            for (int i = 0; i < 14; i++)
            {
                float angle = i / 14f * Mathf.PI * 2f;
                float radius = Random.Range(34f, 43f);
                float height = Random.Range(8f, 18f);
                CreateMeshObject("Distant Alien Spire", rockMesh,
                    new Vector3(Mathf.Sin(angle) * radius, height * 0.35f, Mathf.Cos(angle) * radius),
                    new Vector3(Random.Range(5f, 9f), height, Random.Range(5f, 9f)),
                    i % 2 == 0 ? new Color(0.23f, 0.27f, 0.38f) : new Color(0.31f, 0.25f, 0.40f),
                    Quaternion.Euler(0f, Random.Range(0f, 360f), Random.Range(-8f, 8f)));
            }
        }

        static void CreateFlora()
        {
            Color[] capColors = { new(0.92f, 0.42f, 0.35f), new(0.67f, 0.42f, 0.76f), new(0.35f, 0.70f, 0.67f) };
            for (int i = 0; i < 38; i++)
            {
                Vector3 p = RandomPosition(7f, 23f);
                float h = Random.Range(0.45f, 1.5f);
                GameObject stem = Primitive("Alien Mushroom Stem", PrimitiveType.Cylinder,
                    p + Vector3.up * h * 0.5f, new Vector3(0.10f, h * 0.5f, 0.10f), new Color(0.68f, 0.66f, 0.65f));
                stem.transform.rotation = Quaternion.Euler(Random.Range(-8f, 8f), 0f, Random.Range(-8f, 8f));
                Primitive("Alien Mushroom Cap", PrimitiveType.Sphere, p + Vector3.up * h,
                    new Vector3(0.48f + h * 0.13f, 0.20f + h * 0.06f, 0.48f + h * 0.13f), capColors[i % capColors.Length]);
            }
        }

        static void CreateCrystals()
        {
            Mesh crystal = CreateBipyramid("Alien Crystal");
            Color[] colors = { new(1f, 0.30f, 0.20f), new(0.98f, 0.48f, 0.32f), new(0.35f, 0.77f, 0.73f) };
            for (int cluster = 0; cluster < 12; cluster++)
            {
                Vector3 center = RandomPosition(10f, 22f);
                for (int i = 0; i < 3; i++)
                {
                    float h = Random.Range(0.8f, 2.3f);
                    Vector3 offset = new((i - 1) * 0.35f, h * 0.45f, Random.Range(-0.25f, 0.25f));
                    CreateMeshObject("Crystal", crystal, center + offset,
                        new Vector3(Random.Range(0.28f, 0.5f), h, Random.Range(0.28f, 0.5f)), colors[(cluster + i) % colors.Length],
                        Quaternion.Euler(Random.Range(-12f, 12f), Random.Range(0f, 360f), Random.Range(-12f, 12f)));
                }
            }
        }

        static void CreateSkyLandmarks()
        {
            Mesh planetMesh = CreateOctahedron("Faceted Planet");
            GameObject planet = CreateMeshObject("Ringed Planet", planetMesh, new Vector3(-42f, 47f, 105f),
                Vector3.one * 18f, new Color(0.57f, 0.46f, 0.68f), Quaternion.Euler(18f, 25f, 8f));
            GameObject ring = CreateMeshObject("Planet Ring", CreateRing(), planet.transform.position,
                Vector3.one, new Color(0.76f, 0.55f, 0.67f), Quaternion.Euler(63f, 18f, 20f));
            ring.transform.SetParent(planet.transform, true);
        }

        static void CreateLandmarks()
        {
            CreateRuinComplex();
            CreateWreck();
            CreateMonsterNest();
            CreateRouteLights();
        }

        static void CreateRuinComplex()
        {
            Color stone = new(0.43f, 0.40f, 0.50f);
            Color cap = new(0.61f, 0.55f, 0.62f);
            Vector3 center = new(-13f, 0f, 8.5f);
            Vector3[] columns =
            {
                new(-4.2f, 0f, 1.7f), new(4.2f, 0f, 1.7f),
                new(-4.2f, 0f, 6.2f), new(4.2f, 0f, 6.2f)
            };
            for (int i = 0; i < columns.Length; i++)
            {
                float height = i < 2 ? 4.6f : 3.2f + i * 0.25f;
                Primitive("Ancient Ruin Pillar", PrimitiveType.Cube, center + columns[i] + Vector3.up * height * 0.5f,
                    new Vector3(0.85f, height * 0.5f, 0.85f), stone);
                Primitive("Ruin Pillar Cap", PrimitiveType.Cube, center + columns[i] + Vector3.up * (height + 0.2f),
                    new Vector3(1.15f, 0.25f, 1.15f), cap);
            }
            Primitive("Broken Ruin Lintel", PrimitiveType.Cube, center + new Vector3(0f, 5.1f, 1.7f),
                new Vector3(5.1f, 0.45f, 0.9f), cap).transform.rotation = Quaternion.Euler(0f, 0f, -3f);
            for (int i = 0; i < 6; i++)
                Primitive("Ruin Floor Block", PrimitiveType.Cube, center + new Vector3(-3.5f + i * 1.4f, 0.12f, 4.8f),
                    new Vector3(0.62f, 0.12f, 1.2f), i % 2 == 0 ? stone : cap);
        }

        static void CreateWreck()
        {
            Vector3 center = new(-11f, 2.2f, -3.2f);
            GameObject wreck = new("Crashed Salvage Freighter");
            wreck.transform.position = center;
            Color hull = new(0.63f, 0.34f, 0.24f);
            Color metal = new(0.28f, 0.35f, 0.39f);
            GameObject body = Primitive("Wreck Hull", PrimitiveType.Cylinder, center, new Vector3(2.2f, 4.5f, 2.2f), hull);
            body.transform.SetParent(wreck.transform, true);
            GameObject nose = Primitive("Wreck Nose", PrimitiveType.Cylinder, center + Vector3.up * 5f,
                new Vector3(2.15f, 0.7f, 2.15f), new Color(0.72f, 0.58f, 0.43f));
            nose.transform.SetParent(wreck.transform, true);
            GameObject engine = Primitive("Broken Wreck Engine", PrimitiveType.Cylinder, center - Vector3.up * 4.8f,
                new Vector3(2.25f, 0.8f, 2.25f), metal);
            engine.transform.SetParent(wreck.transform, true);
            for (int i = -1; i <= 1; i++)
            {
                GameObject window = Primitive("Dark Wreck Window", PrimitiveType.Cube,
                    center + new Vector3(0f, i * 1.55f, -2.05f), new Vector3(0.8f, 0.48f, 0.15f), new Color(0.06f, 0.20f, 0.25f));
                window.transform.SetParent(wreck.transform, true);
            }
            wreck.transform.rotation = Quaternion.Euler(8f, 22f, 78f);
            Primitive("Broken Hull Plate", PrimitiveType.Cube, new Vector3(-7.8f, 0.18f, -5.7f),
                new Vector3(3.2f, 0.16f, 1.8f), hull).transform.rotation = Quaternion.Euler(5f, 18f, 12f);
        }

        static void CreateMonsterNest()
        {
            Mesh rock = CreateOctahedron("Nest Rock");
            Vector3 center = new(15f, 0f, -2f);
            Color nestRock = new(0.35f, 0.25f, 0.39f);
            for (int i = 0; i < 7; i++)
            {
                float angle = Mathf.Lerp(-0.25f, Mathf.PI + 0.25f, i / 6f);
                Vector3 p = center + new Vector3(Mathf.Cos(angle) * 4.8f, 1.1f + Mathf.Sin(angle) * 2.8f, Mathf.Sin(angle) * 1.2f + 3.2f);
                CreateMeshObject("Nest Mouth Rock", rock, p, new Vector3(1.8f, 2.2f, 1.6f), nestRock,
                    Quaternion.Euler(Random.Range(-15f, 15f), Random.Range(0f, 360f), Random.Range(-15f, 15f)));
            }
            Color egg = new(0.58f, 0.76f, 0.70f);
            Vector3[] eggs = { new(-2.2f, 0.5f, 2.1f), new(-0.9f, 0.4f, 3.4f), new(1.6f, 0.55f, 2.8f), new(2.8f, 0.38f, 1.6f) };
            foreach (Vector3 offset in eggs)
                Primitive("Alien Egg", PrimitiveType.Sphere, center + offset, new Vector3(0.55f, 0.85f, 0.55f), egg);
        }

        static void CreateRouteLights()
        {
            Vector3[] positions =
            {
                new(0f, 0f, -7f), new(-7f, 0f, -7f), new(-13f, 0f, 3f),
                new(7f, 0f, -5f), new(12f, 0f, -1f), new(0f, 0f, 7f)
            };
            foreach (Vector3 p in positions)
            {
                Primitive("Survey Lamp Pole", PrimitiveType.Cylinder, p + Vector3.up * 1.35f,
                    new Vector3(0.09f, 1.35f, 0.09f), new Color(0.42f, 0.48f, 0.49f));
                GameObject bulb = Primitive("Survey Lamp", PrimitiveType.Sphere, p + Vector3.up * 2.75f,
                    Vector3.one * 0.24f, new Color(1f, 0.67f, 0.32f));
                Light light = bulb.AddComponent<Light>();
                light.type = LightType.Point;
                light.color = new Color(1f, 0.52f, 0.24f);
                light.range = 5.5f;
                light.intensity = 1.2f;
            }
        }

        static Vector3 RandomPosition(float minimumRadius, float maximumRadius)
        {
            for (int attempt = 0; attempt < 20; attempt++)
            {
                float angle = Random.Range(0f, Mathf.PI * 2f);
                float radius = Random.Range(minimumRadius, maximumRadius);
                Vector3 p = new(Mathf.Sin(angle) * radius, 0f, Mathf.Cos(angle) * radius);
                if (!IsNearGameplayLandmark(p)) return p;
            }
            return new Vector3(maximumRadius, 0f, maximumRadius);
        }

        static bool IsNearGameplayLandmark(Vector3 p)
        {
            Vector2 point = new(p.x, p.z);
            Vector2[] centers = { new(0f, -12f), new(0f, 13f), new(-11f, -7f), new(13f, -1f), new(-13f, 8f) };
            foreach (Vector2 center in centers) if (Vector2.Distance(point, center) < 4.5f) return true;
            return false;
        }

        static GameObject Primitive(string name, PrimitiveType type, Vector3 position, Vector3 scale, Color color)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.position = position;
            go.transform.localScale = scale;
            Object.Destroy(go.GetComponent<Collider>());
            go.GetComponent<Renderer>().sharedMaterial = MaterialFor(color);
            return go;
        }

        static GameObject CreateMeshObject(string name, Mesh mesh, Vector3 position, Vector3 scale, Color color, Quaternion rotation)
        {
            GameObject go = new(name);
            go.transform.SetPositionAndRotation(position, rotation);
            go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = MaterialFor(color);
            return go;
        }

        static Material MaterialFor(Color color)
        {
            Color32 key = color;
            if (Materials.TryGetValue(key, out Material material)) return material;
            material = new Material(Shader.Find("Standard")) { color = color };
            material.SetFloat("_Glossiness", 0.08f);
            Materials[key] = material;
            return material;
        }

        static Mesh CreateOctahedron(string name)
        {
            Vector3 top = Vector3.up, bottom = Vector3.down;
            Vector3[] ring = { Vector3.forward, Vector3.right, Vector3.back, Vector3.left };
            List<Vector3> vertices = new(); List<Vector3> normals = new(); List<int> triangles = new();
            for (int i = 0; i < 4; i++)
            {
                AddTriangle(vertices, normals, triangles, top, ring[i], ring[(i + 1) % 4]);
                AddTriangle(vertices, normals, triangles, bottom, ring[(i + 1) % 4], ring[i]);
            }
            Mesh mesh = new() { name = name }; mesh.SetVertices(vertices); mesh.SetNormals(normals); mesh.SetTriangles(triangles, 0); return mesh;
        }

        static Mesh CreateBipyramid(string name)
        {
            Mesh mesh = CreateOctahedron(name);
            return mesh;
        }

        static Mesh CreateRing()
        {
            const int segments = 48; const float inner = 22f, outer = 29f;
            List<Vector3> vertices = new(); List<Vector3> normals = new(); List<int> triangles = new();
            for (int i = 0; i < segments; i++)
            {
                float a = i * Mathf.PI * 2f / segments, b = (i + 1) * Mathf.PI * 2f / segments;
                Vector3 ai = new(Mathf.Cos(a) * inner, 0f, Mathf.Sin(a) * inner);
                Vector3 ao = new(Mathf.Cos(a) * outer, 0f, Mathf.Sin(a) * outer);
                Vector3 bi = new(Mathf.Cos(b) * inner, 0f, Mathf.Sin(b) * inner);
                Vector3 bo = new(Mathf.Cos(b) * outer, 0f, Mathf.Sin(b) * outer);
                AddTriangle(vertices, normals, triangles, ai, ao, bo); AddTriangle(vertices, normals, triangles, ai, bo, bi);
                AddTriangle(vertices, normals, triangles, bo, ao, ai); AddTriangle(vertices, normals, triangles, bi, bo, ai);
            }
            Mesh mesh = new() { name = "Planet Ring" }; mesh.SetVertices(vertices); mesh.SetNormals(normals); mesh.SetTriangles(triangles, 0); return mesh;
        }

        static void AddTriangle(List<Vector3> vertices, List<Vector3> normals, List<int> triangles,
            Vector3 a, Vector3 b, Vector3 c)
        {
            Vector3 normal = Vector3.Cross(b - a, c - a).normalized;
            int index = vertices.Count;
            vertices.Add(a); vertices.Add(b); vertices.Add(c);
            normals.Add(normal); normals.Add(normal); normals.Add(normal);
            triangles.Add(index); triangles.Add(index + 1); triangles.Add(index + 2);
        }
    }
}
