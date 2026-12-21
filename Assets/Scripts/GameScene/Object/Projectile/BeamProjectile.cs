using DG.Tweening;
using GameScene.Dto.Projectile;
using GameScene.ServedObjectComponent;
using GameScene.ServedObjectComponent.Motion;
using UnityEngine;

namespace GameScene.Object.Projectile
{
    /// <summary>
    /// A beam spanning start to end, rather than a shot travelling from one to the other.
    /// The sprite is authored with a left-centre pivot and a nozzle/middle/tip 9-slice (a
    /// left/right spriteBorder in its .meta, spriteMeshType FullRect — the art side's job), so
    /// growing SpriteRenderer.size.x either stretches the middle once in Sliced mode or repeats
    /// it in Tiled mode. The authored ends fit at their full width once the beam is long enough
    /// for both borders. Size.y stays at the sprite's own height and the transform sets thickness.
    /// </summary>
    public class BeamProjectile : MonoBehaviour, IProjectile
    {
        private const float MinimumLength = 0.01f;
        private const float MinimumDuration = 0.05f;
        private const float GrowInFraction = 0.2f;
        private const float FadeOutFraction = 0.3f;
        private const float FlowFrameInterval = 0.0875f;

        [SerializeField] private SpriteRenderer beamRenderer;
        [SerializeField] private SpriteFrameAnimator beamFrames;

        /// <summary>
        /// 투명 여백을 포함한 빔 스프라이트의 월드 단위 높이.
        /// </summary>
        [SerializeField] private float thickness = 2f;

        private float spriteHeight = 1f;
        private PresentationWorld world;
        private GroundedUnitPoseController sustainedLauncher;
        private ProjectileTarget sustainedTarget;
        private float sustainedUntil;
        private bool sustaining;

        internal void Sustain(ProjectileDto dto, GroundedUnitPoseController launcher)
        {
            if (!sustaining)
            {
                world = PresentationWorld.For(this);
                sustainedLauncher = launcher;
                sustaining = true;
                if (beamRenderer != null)
                {
                    ConfigureRenderer();
                    beamFrames?.PlayLoop(FlowFrameInterval);
                }
            }

            sustainedTarget = dto.end;
            sustainedUntil = Time.time + Mathf.Max(dto.duration, MinimumDuration);
            UpdateSustainedBeam();
        }

        internal void Stop()
        {
            if (sustainedLauncher != null && sustainedLauncher.SustainedBeam == this)
            {
                sustainedLauncher.SustainedBeam = null;
                sustainedLauncher.EndSustainedProjectile();
            }
            sustaining = false;
            gameObject.SetActive(false);
            Destroy(gameObject);
        }

        private void LateUpdate()
        {
            if (sustaining)
            {
                UpdateSustainedBeam();
            }
        }

        private void UpdateSustainedBeam()
        {
            if (Time.time >= sustainedUntil || sustainedLauncher == null ||
                !TryGetEnd(sustainedTarget, out Vector3 end) ||
                !sustainedLauncher.TrySustainProjectile(end, sustainedUntil, out Vector3 start))
            {
                Stop();
                return;
            }

            transform.position = start;
            transform.rotation = ProjectileUtil.GetRotation(start, end, world);
            if (beamRenderer != null)
            {
                float length = Mathf.Max(ProjectileUtil.GetCameraPlaneLength(start, end, world), MinimumLength);
                beamRenderer.size = new Vector2(length, spriteHeight);
            }
        }

        public void Init(ProjectileDto projectileDto)
        {
            InitBeam(projectileDto, null);
        }

        internal void InitFromMouth(ProjectileDto projectileDto, Vector3 mouth)
        {
            InitBeam(projectileDto, mouth);
        }

        private void InitBeam(ProjectileDto projectileDto, Vector3? mouth)
        {
            world = PresentationWorld.For(this);
            Vector3 start = mouth ?? ProjectileUtil.GetPosition(projectileDto.start, world);

            if (!TryGetEnd(projectileDto.end, out Vector3 end))
            {
                Destroy(gameObject);
                return;
            }

            transform.position = start;
            transform.rotation = ProjectileUtil.GetRotation(start, end, world);

            if (beamRenderer == null)
            {
                return;
            }

            ConfigureRenderer();

            // The beam lies in the camera plane the same way a stretching arm does (see
            // scene-space.md): a world-space distance is foreshortened along +Z and not along +X,
            // so reach would appear to change with facing. GetCameraPlaneLength matches the length
            // GetRotation already aimed along.
            float length = Mathf.Max(ProjectileUtil.GetCameraPlaneLength(start, end, world), MinimumLength);
            float duration = Mathf.Max(projectileDto.duration, MinimumDuration);
            if (beamFrames != null)
            {
                beamFrames.PlayOnce(duration);
            }

            AnimateBeam(length, duration);
        }

        private void ConfigureRenderer()
        {
            if (beamRenderer.drawMode == SpriteDrawMode.Simple)
            {
                beamRenderer.drawMode = SpriteDrawMode.Tiled;
            }

            // Tiled repeats the sprite along Y too, so a size.y above the sprite's own height
            // stacks that many copies of the water band: 3.2 over a 0.79-unit-tall sprite drew
            // four parallel jets instead of one thick one. size.y therefore stays at the authored
            // height and the transform scales Y to reach the thickness. SpiritBombBeamProjectile
            // hits the same rule and re-creates its Sprite at a matching pixelsPerUnit instead;
            // scaling here keeps the spriteBorder that the .meta authored for the nozzle and tip.
            spriteHeight = beamRenderer.sprite != null ? beamRenderer.sprite.bounds.size.y : 0f;
            if (spriteHeight <= 0f)
            {
                spriteHeight = thickness;
            }

            transform.localScale = new Vector3(1f, thickness / spriteHeight, 1f);
        }

        private void AnimateBeam(float length, float duration)
        {
            Color color = beamRenderer.color;
            beamRenderer.size = new Vector2(0f, spriteHeight);
            beamRenderer.color = new Color(color.r, color.g, color.b, 0f);

            float growIn = duration * GrowInFraction;
            float fadeOut = duration * FadeOutFraction;
            float hold = Mathf.Max(0f, duration - growIn - fadeOut);

            DOTween.Sequence()
                .Append(DOTween.To(() => beamRenderer.size.x,
                        value => beamRenderer.size = new Vector2(value, spriteHeight), length, growIn)
                    .SetEase(Ease.OutQuad))
                .Join(beamRenderer.DOFade(1f, growIn))
                .AppendInterval(hold)
                .Append(beamRenderer.DOFade(0f, fadeOut))
                .SetLink(gameObject)
                .SetTarget(this);
        }

        /// <summary>
        /// 참조 대상이 사라졌으면 빔을 월드 원점으로 그리지 않고 종료한다.
        /// </summary>
        private bool TryGetEnd(ProjectileTarget target, out Vector3 position)
        {
            if (target is ReferenceProjectileTarget reference)
            {
                ServedObject servedObject = PresentationWorld.Find(reference.id, world);
                if (servedObject == null || servedObject.IsDespawning)
                {
                    position = Vector3.zero;
                    return false;
                }

                position = servedObject.transform.position;
                return true;
            }

            position = ProjectileUtil.GetPosition(target, world);
            return true;
        }
    }
}
