using GameScene.Dto.Projectile;
using GameScene.ServedObjectComponent;
using UnityEngine;

namespace GameScene.Object.Projectile
{
    internal sealed class HealingProjectile : MonoBehaviour
    {
        private const string TreeHeal = "LifeTreeHeal";
        private static Material lineMaterial;
        private ServedObject source;
        private ServedObject target;
        private PresentationWorld world;
        private LineRenderer edge;
        private LineRenderer core;
        private float startedAt;
        private float duration;

        internal static bool Supports(string type) => type is TreeHeal or "HealingTotemHeal";

        internal static void Spawn(ProjectileDto dto, PresentationWorld world)
        {
            if (dto.start is not ReferenceProjectileTarget from || dto.end is not ReferenceProjectileTarget to ||
                dto.duration <= 0f) return;
            var source = PresentationWorld.Find(from.id, world);
            var target = PresentationWorld.Find(to.id, world);
            if (source == null || target == null || source.IsDespawning || target.IsDespawning) return;

            var root = new GameObject(dto.type);
            if (world != null) world.Own(root);
            var effect = root.AddComponent<HealingProjectile>();
            effect.world = world;
            effect.source = source;
            effect.target = target;
            effect.startedAt = Time.time;
            effect.duration = dto.duration;
            bool beam = dto.type == TreeHeal;
            effect.edge = effect.CreateLine("Edge", beam ? 17 : 32, !beam, 12);
            effect.core = effect.CreateLine("Core", beam ? 17 : 32, !beam, 13);
            effect.LateUpdate();
            Destroy(root, dto.duration);
        }

        private LineRenderer CreateLine(string label, int count, bool loop, int order)
        {
            var child = new GameObject(label);
            child.transform.SetParent(transform, false);
            var line = child.AddComponent<LineRenderer>();
            if (lineMaterial == null) lineMaterial = new Material(Shader.Find("Sprites/Default"));
            line.sharedMaterial = lineMaterial;
            line.positionCount = count;
            line.loop = loop;
            line.numCapVertices = 4;
            line.sortingOrder = order;
            return line;
        }

        private void LateUpdate()
        {
            if (target == null || target.IsDespawning || source == null || source.IsDespawning)
            {
                Destroy(gameObject);
                return;
            }

            float progress = Mathf.Clamp01((Time.time - startedAt) / duration);
            Vector3 body = target.GetEdgeWorldPositionTowards(target.transform.position, 0f);
            Vector3 up = ProjectileUtil.GetScreenUp(world);
            if (edge.loop)
            {
                DrawPulse(body, up, progress);
                return;
            }

            Vector3 center = source.GetEdgeWorldPositionTowards(source.transform.position, 0f);
            Vector3 start = source.GetEdgeWorldPositionTowards(center + up, .4f);
            for (int i = 0; i < edge.positionCount; i++)
            {
                float t = (float)i / (edge.positionCount - 1);
                float arc = 4f * t * (1f - t);
                float wave = Mathf.Sin((t - progress * 2f) * Mathf.PI * 2f);
                SetPoint(i, Vector3.Lerp(start, body, t) + up * (arc * (.22f + .06f * wave)));
            }
            Style(.13f + .018f * Mathf.Sin(progress * Mathf.PI * 4f), Mathf.Clamp01((1f - progress) * 8f));
        }

        private void DrawPulse(Vector3 body, Vector3 up, float progress)
        {
            var camera = world != null ? world.Camera : Camera.main;
            var right = camera != null ? camera.transform.right : Vector3.right;
            var sprite = target.BodySprite;
            float size = sprite != null ? Mathf.Clamp(sprite.bounds.extents.x, .32f, 1.1f) : .45f;
            float phase = Mathf.Repeat(progress * 2f, 1f);
            float radius = size * (.9f + phase * .65f);
            var center = body + up * ((phase - .5f) * size * 1.6f);
            for (int i = 0; i < edge.positionCount; i++)
            {
                float angle = 2f * Mathf.PI * i / edge.positionCount;
                SetPoint(i, center + (right * Mathf.Cos(angle) + up * (.42f * Mathf.Sin(angle))) * radius);
            }
            Style(.095f, Mathf.Sin(phase * Mathf.PI));
        }

        private void SetPoint(int index, Vector3 point)
        {
            edge.SetPosition(index, point);
            core.SetPosition(index, point);
        }

        private void Style(float width, float alpha)
        {
            edge.widthMultiplier = width;
            core.widthMultiplier = width * .45f;
            edge.startColor = edge.endColor = new Color(.14f, .8f, .26f, alpha * .92f);
            core.startColor = core.endColor = new Color(1f, 1f, .68f, alpha);
        }
    }
}
