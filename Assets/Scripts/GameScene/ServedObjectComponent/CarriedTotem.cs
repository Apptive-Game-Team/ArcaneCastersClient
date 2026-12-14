using GameScene.Object;
using UnityEngine;

namespace GameScene.ServedObjectComponent
{
    // Only move the sprite. The server owns the pickup position.
    internal sealed class CarriedTotem
    {
        private readonly ServedObject owner;
        private readonly SpriteRenderer sprite;
        private readonly SpriteRenderer shadow;
        private readonly Vector3 position;
        private readonly Vector3 scale;
        private readonly Quaternion rotation;
        private readonly int order;
        private readonly bool shadowEnabled;
        private int? carrierId;
        private bool attached;

        public ServedObject Carrier { get; private set; }

        public CarriedTotem(ServedObject owner)
        {
            this.owner = owner;
            sprite = owner.BodySprite;
            Transform body = sprite.transform;
            position = body.localPosition;
            rotation = body.localRotation;
            scale = body.localScale;
            order = sprite.sortingOrder;
            shadow = owner.transform.Find("Shadow")?.GetComponent<SpriteRenderer>();
            shadowEnabled = shadow != null && shadow.enabled;
        }

        public void SetCarrier(int? id)
        {
            if (id == carrierId) return;
            Restore();
            carrierId = id;
            Follow();
        }

        public void Follow()
        {
            if (!carrierId.HasValue) return;
            if (Carrier == null)
                Carrier = PresentationWorld.Find(carrierId.Value, owner.PresentationWorld);
            if (Carrier == null || Carrier.IsDespawning || Carrier.BodySprite == null ||
                Carrier.BodySprite.sprite == null || sprite.sprite == null)
            {
                ReleasePose();
                return;
            }

            var unit = Carrier.BodySprite;
            var bounds = unit.sprite.bounds;
            var unitTransform = unit.transform;
            var camera = PresentationWorld.CameraFor(owner);
            var facing = camera != null ? camera.transform.rotation : unitTransform.rotation;
            var right = facing * Vector3.right;
            var up = facing * Vector3.up;
            float back = unit.flipX ? 1f : -1f;
            float height = unitTransform.TransformVector(0f, bounds.size.y, 0f).magnitude;
            float width = unitTransform.TransformVector(bounds.size.x, 0f, 0f).magnitude;
            var center = unitTransform.TransformPoint(bounds.center)
                         + right * (back * Mathf.Min(width, height) * 0.33f)
                         + up * (height * 0.06f);

            var body = sprite.transform;
            float fullHeight = sprite.sprite.bounds.size.y * Mathf.Abs(scale.y * body.parent.lossyScale.y);
            float ratio = Mathf.Min(0.48f, height * 0.63f / Mathf.Max(0.001f, fullHeight));
            body.localScale = scale * ratio;
            body.rotation = facing * Quaternion.Euler(0f, 0f, -back * 19f);
            body.position = center - body.TransformVector(sprite.sprite.bounds.center);
            sprite.sortingOrder = unit.sortingOrder - 1;
            if (shadow != null) shadow.enabled = false;
            attached = true;
        }

        private void ReleasePose()
        {
            Carrier = null;
            if (!attached) return;
            attached = false;
            var body = sprite.transform;
            body.localPosition = position;
            body.localRotation = rotation;
            body.localScale = scale;
            sprite.sortingOrder = order;
            if (shadow != null) shadow.enabled = shadowEnabled;
        }

        public void Restore()
        {
            carrierId = null;
            ReleasePose();
        }
    }
}
