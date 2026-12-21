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
        private static Material glowMaterial;
        private static Sprite sparkle;
        private static readonly int MainTexture = Shader.PropertyToID("_MainTex");
        private static readonly int Sweep = Shader.PropertyToID("_Sweep");
        private SpriteRenderer lightLayer;
        private SpriteRenderer[] sparks;
        private MaterialPropertyBlock properties;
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
            if (dto.type == TreeHeal)
            {
                effect.edge = effect.CreateLine("Edge", 12);
                effect.core = effect.CreateLine("Core", 13);
            }
            else effect.CreateLight();
            effect.LateUpdate();
            Destroy(root, dto.duration);
        }

        private LineRenderer CreateLine(string label, int order)
        {
            var child = new GameObject(label);
            child.transform.SetParent(transform, false);
            var line = child.AddComponent<LineRenderer>();
            if (lineMaterial == null) lineMaterial = new Material(Shader.Find("Sprites/Default"));
            line.sharedMaterial = lineMaterial;
            line.positionCount = 17;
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
            if (lightLayer != null)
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
            var sprite = target.BodySprite;
            if (sprite == null || sprite.sprite == null || !sprite.enabled)
            {
                Destroy(gameObject);
                return;
            }

            // 몸체의 애니메이션과 좌우 반전을 그대로 따르고 피격 색상은 건드리지 않는다.
            lightLayer.sprite = sprite.sprite;
            lightLayer.flipX = sprite.flipX;
            lightLayer.flipY = sprite.flipY;
            lightLayer.transform.SetPositionAndRotation(sprite.transform.position, sprite.transform.rotation);
            lightLayer.transform.localScale = sprite.transform.lossyScale;
            lightLayer.sortingLayerID = sprite.sortingLayerID;
            lightLayer.sortingOrder = sprite.sortingOrder + 1;
            var bounds = sprite.sprite.bounds;
            properties.SetTexture(MainTexture, sprite.sprite.texture);
            properties.SetVector(Sweep, new Vector4(bounds.min.y, 1f / bounds.size.y, progress, 0));
            lightLayer.SetPropertyBlock(properties);

            var camera = world != null ? world.Camera : Camera.main;
            var right = camera != null ? camera.transform.right : Vector3.right;
            float width = Mathf.Clamp(sprite.bounds.extents.x, .32f, 1.1f);
            float height = Mathf.Abs(bounds.extents.y * sprite.transform.lossyScale.y);
            for (int i = 0; i < sparks.Length; i++)
            {
                var spark = sparks[i];
                float t = Mathf.Clamp01((progress - i * .044f) / .69f);
                float shine = Mathf.Sin(t * Mathf.PI);
                float x = Mathf.Sin(i * 2.4f + .4f) * (.66f + .55f * t);
                float y = -.83f + t * (1.55f + .22f * (i % 3));
                spark.transform.position = body + right * (x * width) + up * (y * height);
                if (camera != null) spark.transform.rotation = camera.transform.rotation;
                spark.transform.localScale = Vector3.one * (shine * (.17f + .045f * (i % 3)));
                spark.color = new Color(.88f, 1f, .53f, shine);
            }
        }

        private void CreateLight()
        {
            if (glowMaterial == null) glowMaterial = new Material(Resources.Load<Shader>("Materials/HealingLight"));
            properties = new MaterialPropertyBlock();
            lightLayer = CreateSprite("Light");
            lightLayer.sharedMaterial = glowMaterial;
            if (sparkle == null) sparkle = CreateSparkle();
            sparks = new SpriteRenderer[8];
            for (int i = 0; i < sparks.Length; i++)
            {
                sparks[i] = CreateSprite("Spark");
                sparks[i].sprite = sparkle;
                sparks[i].sortingOrder = 13;
            }
        }

        private SpriteRenderer CreateSprite(string label)
        {
            var child = new GameObject(label);
            child.transform.SetParent(transform, false);
            return child.AddComponent<SpriteRenderer>();
        }

        private static Sprite CreateSparkle()
        {
            const int size = 32;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = (x + .5f) / size * 2f - 1f;
                float v = (y + .5f) / size * 2f - 1f;
                float cross = Mathf.Abs(u) + Mathf.Abs(v) + 7f * Mathf.Abs(u * v);
                float alpha = Mathf.Clamp01((.94f - cross) * 4f) + .36f * Mathf.Exp(-5f * (u * u + v * v));
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(alpha)));
            }
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0, 0, size, size), Vector2.one * .5f, size, 0, SpriteMeshType.FullRect);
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
