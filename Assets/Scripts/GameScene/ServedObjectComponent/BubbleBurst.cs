using UnityEngine;
using UnityEngine.UI;

namespace GameScene.ServedObjectComponent
{
    // The last hit removes the bubble prefab in the same frame. Keep its burst on the unit.
    [ExecuteAlways]
    public sealed class BubbleBurst : MaskableGraphic
    {
        private const float Duration = 0.32f;
        private float age;

        public static void Play(Transform owner, BubbleLayerRings source)
        {
            var canvasObject = new GameObject("Bubble pop", typeof(RectTransform), typeof(Canvas));
            canvasObject.layer = source.gameObject.layer;
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingLayerID = source.canvas.sortingLayerID;
            canvas.sortingOrder = source.canvas.sortingOrder;
            canvas.worldCamera = source.canvas.worldCamera;
            var root = (RectTransform)canvasObject.transform;
            var rect = source.rectTransform;
            root.SetPositionAndRotation(rect.TransformPoint(rect.rect.center), rect.rotation);
            root.sizeDelta = rect.rect.size;
            root.localScale = rect.lossyScale;
            root.SetParent(owner, true);

            var child = new GameObject("Droplets", typeof(RectTransform), typeof(CanvasRenderer));
            child.layer = canvasObject.layer;
            var transform = (RectTransform)child.transform;
            transform.SetParent(root, false);
            transform.sizeDelta = rect.rect.size;
            var burst = child.AddComponent<BubbleBurst>();
            burst.raycastTarget = false;
            burst.useLegacyMeshGeneration = false;
        }

        private void Update()
        {
            if (!Application.isPlaying) return;
            age += Time.deltaTime;
            if (age >= Duration) Destroy(transform.parent.gameObject);
            else SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var rim = BubbleLayerRings.Rim;
            float t = Mathf.Clamp01(age / Duration);
            float split = Mathf.Clamp01((t - 0.17f) / 0.48f);
            float size = rectTransform.rect.width;
            float expansion = 1f + 0.12f * Mathf.Min(1f, t / 0.17f);
            var tint = new Color(0.52f, 0.86f, 1f, 0.72f * (1f - t * t));
            for (int i = 0; i < rim.Length; i++)
            {
                Vector2 a = rim[i], b = rim[(i + 1) % rim.Length];
                float speed = 0.26f + (i % 3) * 0.07f;
                Vector2 offset = (a * speed * t + Vector2.down * (0.22f * t * t)) * size;
                if (split < 1f)
                {
                    var start = Vector2.Lerp(a, b, split * 0.5f) * size * expansion;
                    var end = Vector2.Lerp(b, a, split * 0.5f) * size * expansion;
                    int first = mesh.currentVertCount;
                    mesh.AddVert(offset + start * 0.986f, tint, Vector2.zero);
                    mesh.AddVert(offset + start * 1.014f, tint, Vector2.zero);
                    mesh.AddVert(offset + end * 1.014f, tint, Vector2.zero);
                    mesh.AddVert(offset + end * 0.986f, tint, Vector2.zero);
                    mesh.AddTriangle(first, first + 1, first + 2);
                    mesh.AddTriangle(first, first + 2, first + 3);
                }
                if (split > 0f)
                {
                    float radius = size * (0.018f + 0.006f * (i % 3)) * Mathf.Sin(Mathf.PI * t);
                    Drop(mesh, offset + a * size * expansion, radius, tint);
                }
            }
        }

        private static void Drop(VertexHelper mesh, Vector2 center, float radius, Color tint)
        {
            int first = mesh.currentVertCount;
            mesh.AddVert(center, tint, Vector2.zero);
            const int sides = 8;
            for (int i = 0; i < sides; i++)
            {
                float angle = i * (2f * Mathf.PI / sides);
                var edge = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                mesh.AddVert(center + edge * radius, tint, Vector2.zero);
                mesh.AddTriangle(first, first + 1 + i, first + 1 + (i + 1) % sides);
            }
        }
    }
}
