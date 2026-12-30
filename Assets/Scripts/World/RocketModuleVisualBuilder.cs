using System.Collections.Generic;
using UnityEngine;

namespace RocketRescue.World
{
    public static class RocketModuleVisualBuilder
    {
        static readonly Dictionary<Color32, Material> Materials = new();

        public static void Build(GameObject root, RocketModuleType type)
        {
            Renderer rootRenderer = root.GetComponent<Renderer>();
            if (rootRenderer != null) rootRenderer.enabled = false;

            GameObject holder = new("Module Visual");
            holder.transform.SetParent(root.transform, false);
            Vector3 scale = root.transform.localScale;
            holder.transform.localScale = new Vector3(1f / scale.x, 1f / scale.y, 1f / scale.z);

            switch (type)
            {
                case RocketModuleType.Engine: BuildEngine(holder.transform); break;
                case RocketModuleType.Fuel: BuildFuelCell(holder.transform); break;
                case RocketModuleType.Navigator: BuildNavigationCore(holder.transform); break;
            }
        }

        static void BuildEngine(Transform parent)
        {
            Color iron = new(0.20f, 0.25f, 0.28f);
            Color casing = new(0.67f, 0.29f, 0.16f);
            Part("Engine Core", PrimitiveType.Cylinder, parent, Vector3.zero, new Vector3(1.05f, 1.75f, 1.05f), iron);
            foreach (float y in new[] { -1.45f, 0f, 1.45f })
                Part("Engine Reinforcement", PrimitiveType.Cylinder, parent, new Vector3(0f, y, 0f), new Vector3(1.22f, 0.18f, 1.22f), casing);
            for (int i = 0; i < 6; i++)
            {
                float angle = i / 6f * Mathf.PI * 2f;
                Vector3 p = new(Mathf.Sin(angle) * 0.83f, -1.92f, Mathf.Cos(angle) * 0.83f);
                Part("Engine Nozzle", PrimitiveType.Cylinder, parent, p, new Vector3(0.27f, 0.42f, 0.27f), new Color(0.10f, 0.14f, 0.16f));
            }
            Part("Engine Power Cell", PrimitiveType.Cube, parent, new Vector3(0f, 0.35f, -1.05f),
                new Vector3(0.62f, 0.72f, 0.20f), new Color(1f, 0.38f, 0.08f), true);
        }

        static void BuildFuelCell(Transform parent)
        {
            Color tank = new(0.32f, 0.58f, 0.48f);
            Color frame = new(0.18f, 0.25f, 0.27f);
            Part("Fuel Tank", PrimitiveType.Cylinder, parent, Vector3.zero, new Vector3(0.68f, 1.05f, 0.68f), tank);
            Part("Fuel Tank Cap", PrimitiveType.Cylinder, parent, new Vector3(0f, 1.12f, 0f), new Vector3(0.48f, 0.16f, 0.48f), frame);
            Part("Fuel Tank Valve", PrimitiveType.Sphere, parent, new Vector3(0f, 1.37f, 0f), Vector3.one * 0.22f,
                new Color(1f, 0.65f, 0.20f), true);
            foreach (float y in new[] { -0.82f, 0.82f })
                Part("Fuel Tank Band", PrimitiveType.Cylinder, parent, new Vector3(0f, y, 0f), new Vector3(0.79f, 0.12f, 0.79f), frame);
            for (int side = -1; side <= 1; side += 2)
                Part("Fuel Guard", PrimitiveType.Cube, parent, new Vector3(side * 0.74f, 0f, 0f), new Vector3(0.10f, 0.92f, 0.12f), frame);
        }

        static void BuildNavigationCore(Transform parent)
        {
            Color core = new(0.30f, 0.75f, 0.84f);
            Part("Navigation Crystal", PrimitiveType.Sphere, parent, Vector3.zero, Vector3.one * 0.72f, core, true);
            Mesh ringMesh = CreateRingMesh();
            Color ringColor = new(0.48f, 0.31f, 0.68f);
            MeshPart("Navigation Ring X", ringMesh, parent, Vector3.zero, Vector3.one, ringColor, Quaternion.Euler(90f, 0f, 0f));
            MeshPart("Navigation Ring Y", ringMesh, parent, Vector3.zero, Vector3.one * 1.12f, ringColor, Quaternion.Euler(0f, 0f, 90f));
            MeshPart("Navigation Ring Z", ringMesh, parent, Vector3.zero, Vector3.one * 0.88f,
                new Color(1f, 0.50f, 0.18f), Quaternion.identity);
            for (int i = 0; i < 3; i++)
            {
                float angle = i / 3f * Mathf.PI * 2f;
                Part("Navigation Node", PrimitiveType.Sphere, parent,
                    new Vector3(Mathf.Sin(angle) * 1.05f, Mathf.Cos(angle) * 1.05f, 0f), Vector3.one * 0.16f,
                    new Color(1f, 0.62f, 0.24f), true);
            }
        }

        static GameObject Part(string name, PrimitiveType type, Transform parent, Vector3 position, Vector3 scale,
            Color color, bool emissive = false)
        {
            GameObject part = GameObject.CreatePrimitive(type);
            part.name = name;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            part.transform.localScale = scale;
            Object.Destroy(part.GetComponent<Collider>());
            part.GetComponent<Renderer>().sharedMaterial = MaterialFor(color, emissive);
            return part;
        }

        static void MeshPart(string name, Mesh mesh, Transform parent, Vector3 position, Vector3 scale,
            Color color, Quaternion rotation)
        {
            GameObject part = new(name);
            part.transform.SetParent(parent, false);
            part.transform.SetLocalPositionAndRotation(position, rotation);
            part.transform.localScale = scale;
            part.AddComponent<MeshFilter>().sharedMesh = mesh;
            part.AddComponent<MeshRenderer>().sharedMaterial = MaterialFor(color, true);
        }

        static Material MaterialFor(Color color, bool emissive)
        {
            Color32 key = color;
            if (Materials.TryGetValue(key, out Material material)) return material;
            material = new Material(Shader.Find("Standard")) { color = color };
            material.SetFloat("_Glossiness", 0.12f);
            if (emissive)
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", color * 1.7f);
            }
            Materials[key] = material;
            return material;
        }

        static Mesh CreateRingMesh()
        {
            const int segments = 24;
            const float inner = 0.83f, outer = 0.96f;
            List<Vector3> vertices = new(); List<int> triangles = new();
            for (int i = 0; i < segments; i++)
            {
                float a = i * Mathf.PI * 2f / segments;
                float b = (i + 1) * Mathf.PI * 2f / segments;
                int v = vertices.Count;
                vertices.Add(new Vector3(Mathf.Cos(a) * inner, Mathf.Sin(a) * inner, 0f));
                vertices.Add(new Vector3(Mathf.Cos(a) * outer, Mathf.Sin(a) * outer, 0f));
                vertices.Add(new Vector3(Mathf.Cos(b) * outer, Mathf.Sin(b) * outer, 0f));
                vertices.Add(new Vector3(Mathf.Cos(b) * inner, Mathf.Sin(b) * inner, 0f));
                triangles.AddRange(new[] { v, v + 1, v + 2, v, v + 2, v + 3, v + 2, v + 1, v, v + 3, v + 2, v });
            }
            Mesh mesh = new() { name = "Navigation Ring" };
            mesh.SetVertices(vertices); mesh.SetTriangles(triangles, 0); mesh.RecalculateNormals();
            return mesh;
        }
    }
}
