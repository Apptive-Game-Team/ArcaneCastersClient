using GameScene.Dto.Projectile;
using UnityEngine;

namespace GameScene.Object.Projectile
{
    /// <summary>두 적 사이의 짧은 번개를 밝은 중심선과 바깥 전류선으로 표시한다.</summary>
    public sealed class ElectricSpearmanChainProjectile : MonoBehaviour, IProjectile
    {
        private LineRenderer outer;
        private LineRenderer core;
        private Material material;
        private float duration;
        private float elapsed;

        public void Init(ProjectileDto dto)
        {
            var world = PresentationWorld.For(this);
            Vector3 start = ProjectileUtil.GetPosition(dto.start, world);
            Vector3 end = ProjectileUtil.GetPosition(dto.end, world);
            Vector3 direction = end - start;
            Camera camera = PresentationWorld.CameraFor(this);
            Vector3 forward = camera != null ? camera.transform.forward : Vector3.up;
            Vector3 perpendicular = Vector3.Cross(direction, forward).normalized;
            float amplitude = Mathf.Min(direction.magnitude * 0.12f, 0.16f);
            duration = Mathf.Max(dto.duration, 0.01f);

            var points = new Vector3[7];
            for (int i = 0; i < points.Length; i++)
            {
                float progress = i / (float)(points.Length - 1);
                float offset = i == 0 || i == points.Length - 1 ? 0f : (i % 2 == 0 ? 1f : -1f) * amplitude;
                points[i] = Vector3.Lerp(start, end, progress) + perpendicular * offset;
            }

            material = new Material(Shader.Find("Sprites/Default"));
            outer = CreateLine("Outer", points, 0.15f, 14);
            core = CreateLine("Core", points, 0.055f, 15);
            ApplyAlpha(1f);
        }

        private LineRenderer CreateLine(string lineName, Vector3[] points, float width, int order)
        {
            var child = new GameObject(lineName);
            child.transform.SetParent(transform, false);
            var line = child.AddComponent<LineRenderer>();
            line.sharedMaterial = material;
            line.useWorldSpace = true;
            line.sortingOrder = order;
            line.widthMultiplier = width;
            line.numCapVertices = 2;
            line.positionCount = points.Length;
            line.SetPositions(points);
            return line;
        }

        private void Update()
        {
            if (outer == null || core == null) return;
            elapsed += Time.deltaTime;
            ApplyAlpha(1f - Mathf.Clamp01(elapsed / duration));
        }

        private void ApplyAlpha(float alpha)
        {
            outer.startColor = outer.endColor = new Color(0.25f, 0.68f, 1f, alpha);
            core.startColor = core.endColor = new Color(0.92f, 0.98f, 1f, alpha);
        }

        private void OnDestroy()
        {
            if (material != null) Destroy(material);
        }
    }
}
