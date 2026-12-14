using System.Collections.Generic;
using GameScene.Dto;
using UnityEngine;
using UnityEngine.UI;

namespace GameScene.ServedObjectComponent
{
    [ExecuteAlways]
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class BubbleLayerRings : MaskableGraphic
    {
        // The silhouette follows the facets of Assets/Art/Images/Effect/Bubble.png.
        internal static readonly Vector2[] Rim =
        {
            new(0.03f, 0.50f), new(0.31f, 0.34f), new(0.50f, 0.07f),
            new(0.49f, -0.09f), new(0.41f, -0.33f), new(0.05f, -0.50f),
            new(-0.33f, -0.38f), new(-0.50f, -0.08f), new(-0.47f, 0.17f),
            new(-0.26f, 0.39f)
        };

        private int layerCount;
        private RectTransform fillRect;

        private static float ScaleFor(int count) => 1f - (3 - count) * 0.10f;

        public void Pop(Transform owner)
        {
            if (layerCount == 0 || owner == null) return;
            BubbleBurst.Play(owner, this);
            SetCount(layerCount - 1);
        }

        public static BubbleLayerRings Attach(Image fill)
        {
            var child = new GameObject("Bubble rings", typeof(RectTransform));
            child.SetActive(false);
            child.layer = fill.gameObject.layer;
            var rings = child.AddComponent<BubbleLayerRings>();
            rings.fillRect = fill.rectTransform;
            rings.useLegacyMeshGeneration = false;
            rings.raycastTarget = false;
            RectTransform rect = rings.rectTransform;
            rect.SetParent(fill.rectTransform, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.sizeDelta = Vector2.zero;
            rect.anchoredPosition = Vector2.zero;
            child.SetActive(true);
            return rings;
        }

        public void UpdateLayers(List<Gauge> gauges)
        {
            // Read only this frame. An older server sends Bubble without a count.
            int count = 1;
            if (gauges != null)
            {
                foreach (var gauge in gauges)
                {
                    if (gauge?.category != "BUBBLE_LAYERS") continue;
                    count = Mathf.Clamp(Mathf.RoundToInt(gauge.value), 1, 3);
                    break;
                }
            }

            SetCount(count);
        }

        private void SetCount(int count)
        {
            if (layerCount == count) return;
            layerCount = count;
            // Keep the centre fixed as the bottom-pivoted fill contracts.
            float scale = count == 0 ? 0f : ScaleFor(count);
            fillRect.localScale = new Vector3(scale, scale, 1f);
            fillRect.anchoredPosition = Vector2.up * (fillRect.rect.height * (1f - scale) * 0.5f);
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect rect = rectTransform.rect;
            float diameter = Mathf.Min(rect.width, rect.height);
            for (int i = 0; i < layerCount; i++)
            {
                float scale = ScaleFor(i + 1) / ScaleFor(layerCount);
                DrawRim(mesh, rect.center, diameter * (scale - 0.012f), diameter * (scale + 0.012f),
                    new Color32(128, 212, 240, 155));
            }
        }

        private static void DrawRim(VertexHelper mesh, Vector2 center, float inner, float outer, Color32 tint)
        {
            int first = mesh.currentVertCount;
            for (int i = 0; i < Rim.Length; i++)
            {
                mesh.AddVert(center + Rim[i] * inner, tint, Vector2.zero);
                mesh.AddVert(center + Rim[i] * outer, tint, Vector2.zero);
            }
            for (int i = 0; i < Rim.Length; i++)
            {
                int start = first + 2 * i;
                int next = first + 2 * ((i + 1) % Rim.Length);
                mesh.AddTriangle(start, start + 1, next);
                mesh.AddTriangle(next, start + 1, next + 1);
            }
        }
    }
}
