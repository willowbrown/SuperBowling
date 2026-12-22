using System.Collections.Generic;
using UnityEngine;

namespace SuperBowling
{
    /// <summary>Materials, meshes, textures and primitives built from code.</summary>
    public static class Art
    {
        private static Material baseMaterial;
        private static Material emissiveMaterial;

        public static Material Mat(Color color, float smoothness = 0.4f, float metallic = 0f)
        {
            if (baseMaterial == null) baseMaterial = Resources.Load<Material>("SB_Base");
            var m = new Material(baseMaterial) { color = color };
            m.SetFloat("_Glossiness", smoothness);
            m.SetFloat("_Metallic", metallic);
            return m;
        }

        public static Material Glow(Color color, float intensity = 1.4f)
        {
            if (emissiveMaterial == null) emissiveMaterial = Resources.Load<Material>("SB_Emissive");
            var m = new Material(emissiveMaterial) { color = color * 0.3f };
            m.SetColor("_EmissionColor", color * intensity);
            return m;
        }

        public static GameObject Box(Transform parent, string name, Vector3 center, Vector3 size,
            Material material, bool collider = true, PhysicsMaterial physics = null)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = center;
            go.transform.localScale = size;
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
            var c = go.GetComponent<BoxCollider>();
            if (!collider) Object.Destroy(c);
            else if (physics != null) c.sharedMaterial = physics;
            return go;
        }

        public static GameObject Ball(Transform parent, string name, Vector3 center, float diameter, Material material)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = name;
            Object.Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = center;
            go.transform.localScale = Vector3.one * diameter;
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
            return go;
        }

        /// <summary>
        /// Surface of revolution around Y. profile.x is the radius, profile.y the height.
        /// bandMaterial returns the submesh index for the band above profile point i.
        /// </summary>
        public static Mesh Lathe(Vector2[] profile, int segments, int submeshes, System.Func<int, int> bandMaterial)
        {
            var vertices = new List<Vector3>();
            var triangles = new List<int>[submeshes];
            for (int i = 0; i < submeshes; i++) triangles[i] = new List<int>();

            foreach (var p in profile)
                for (int s = 0; s <= segments; s++)
                {
                    float a = s * Mathf.PI * 2f / segments;
                    vertices.Add(new Vector3(Mathf.Cos(a) * p.x, p.y, Mathf.Sin(a) * p.x));
                }

            int ring = segments + 1;
            for (int i = 0; i < profile.Length - 1; i++)
            {
                var list = triangles[bandMaterial(i)];
                for (int s = 0; s < segments; s++)
                {
                    int a = i * ring + s, b = a + 1, c = a + ring, d = c + 1;
                    list.Add(a); list.Add(c); list.Add(b);
                    list.Add(b); list.Add(c); list.Add(d);
                }
            }

            // Flat base.
            int center = vertices.Count;
            vertices.Add(new Vector3(0f, profile[0].y, 0f));
            int first = vertices.Count;
            for (int s = 0; s <= segments; s++) vertices.Add(vertices[s]);
            for (int s = 0; s < segments; s++)
            {
                triangles[0].Add(center);
                triangles[0].Add(first + s);
                triangles[0].Add(first + s + 1);
            }

            var mesh = new Mesh { name = "Lathe" };
            mesh.SetVertices(vertices);
            mesh.subMeshCount = submeshes;
            for (int i = 0; i < submeshes; i++) mesh.SetTriangles(triangles[i], i);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Maple strip flooring running along the lane.</summary>
        public static Texture2D Wood(int boards, Color light, Color dark, int seed)
        {
            const int perBoard = 8;
            int width = boards * perBoard;
            const int height = 1024;
            var random = new System.Random(seed);
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, true)
            {
                wrapMode = TextureWrapMode.Repeat,
                anisoLevel = 9
            };
            var pixels = new Color[width * height];

            for (int b = 0; b < boards; b++)
            {
                float tone = (float)random.NextDouble();
                float offset = (float)random.NextDouble() * 100f;
                for (int x = 0; x < perBoard; x++)
                    for (int y = 0; y < height; y++)
                    {
                        float grain = Mathf.PerlinNoise(offset + x * 0.35f, y * 0.02f);
                        Color c = Color.Lerp(dark, light, Mathf.Clamp01(tone * 0.5f + grain * 0.65f));
                        if (x == 0) c *= 0.82f;
                        c.a = 1f;
                        pixels[y * width + b * perBoard + x] = c;
                    }
            }
            tex.SetPixels(pixels);
            tex.Apply(true);
            return tex;
        }

        public static TextMesh Label(Transform parent, string text, Vector3 position, float size, Color color)
        {
            var go = new GameObject("Label " + text);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            var tm = go.AddComponent<TextMesh>();
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            tm.font = font;
            go.GetComponent<MeshRenderer>().sharedMaterial = font.material;
            tm.text = text;
            tm.fontSize = 96;
            tm.characterSize = size;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.fontStyle = FontStyle.Bold;
            tm.color = color;
            return tm;
        }
    }
}
