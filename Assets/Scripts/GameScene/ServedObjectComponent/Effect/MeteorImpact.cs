using UnityEngine;

namespace GameScene.ServedObjectComponent.Effect
{
    public sealed class MeteorImpact : MonoBehaviour
    {
        private const int Segments = 40;
        private const int Stones = 10;
        private const float Lifetime = 0.42f;
        private readonly Vector3[] vertices = new Vector3[(Segments + Stones) * 4];
        private readonly Color[] colors = new Color[(Segments + Stones) * 4];
        private Mesh mesh;
        private Material material;
        private float start;

        public static void Play(Vector3 point)
        {
            Shader shader = Shader.Find("Sprites/Default");
            if (shader == null) return;

            var root = new GameObject("MeteorImpact");
            root.transform.position = new Vector3(point.x, 0.045f, point.z);
            root.AddComponent<MeteorImpact>().Initialize(shader);
        }

        private void Initialize(Shader shader)
        {
            start = Time.time;
            material = new Material(shader);
            mesh = new Mesh { name = "Meteor debris" };
            mesh.MarkDynamic();
            gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            gameObject.AddComponent<MeshRenderer>().sharedMaterial = material;
            int[] indices = new int[(Segments + Stones) * 6];
            for (int i = 0, j = 0; i < vertices.Length; i += 4)
            {
                indices[j++] = i;
                indices[j++] = i + 1;
                indices[j++] = i + 2;
                indices[j++] = i;
                indices[j++] = i + 2;
                indices[j++] = i + 3;
            }
            Draw(0f);
            mesh.triangles = indices;
        }

        private void Update()
        {
            float age = Time.time - start;
            if (age >= Lifetime)
            {
                Destroy(gameObject);
                return;
            }
            Draw(age);
        }

        private static Vector3 Direction(float angle)
        {
            return new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
        }

        private void Draw(float age)
        {
            float fade = Mathf.Clamp01(1f - age / 0.24f);
            float radius = 0.18f + 1.35f * (1f - fade * fade);
            float inner = radius - 0.13f * fade;
            Color rim = new Color(1f, 0.79f, 0.38f, fade);
            Color trail = new Color(1f, 0.3f, 0.06f, 0f);
            for (int i = 0; i < Segments; i++)
            {
                int v = i * 4;
                Vector3 a = Direction(i * 2f * Mathf.PI / Segments);
                Vector3 b = Direction((i + 1) * 2f * Mathf.PI / Segments);
                vertices[v] = a * radius;
                vertices[v + 1] = b * radius;
                vertices[v + 2] = b * inner;
                vertices[v + 3] = a * inner;
                colors[v] = colors[v + 1] = rim;
                colors[v + 2] = colors[v + 3] = trail;
            }

            for (int i = 0; i < Stones; i++)
            {
                int v = (Segments + i) * 4;
                float t = Mathf.Clamp01(age / (Lifetime - i % 4 * 0.032f));
                Vector3 dir = Direction(i * 2.4f);
                Vector3 center = dir * (0.14f + t * (0.75f + i % 3 * 0.32f))
                    + Vector3.up * (4f * t * (1f - t) * (0.42f + i % 5 * 0.14f));
                float size = (0.08f + i % 3 * 0.03f) * Mathf.Clamp01((1f - t) * 4f);
                Vector3 axis = Direction(i + t * 5f) * size;
                vertices[v] = center - axis;
                vertices[v + 1] = center + Vector3.up * size;
                vertices[v + 2] = center + axis;
                vertices[v + 3] = center - Vector3.up * Mathf.Min(center.y, size * 0.7f);
                colors[v + 1] = new Color(1f, 0.63f, 0.24f);
                colors[v] = colors[v + 2] = new Color(0.48f, 0.24f, 0.12f);
                colors[v + 3] = new Color(0.15f, 0.08f, 0.06f);
            }
            mesh.vertices = vertices;
            mesh.colors = colors;
            mesh.RecalculateBounds();
        }

        private void OnDestroy()
        {
            Destroy(mesh);
            Destroy(material);
        }
    }
}
