using UnityEngine;

namespace GameScene.ServedObjectComponent.Effect
{
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class BurnAuraWave : MonoBehaviour
    {
        [SerializeField] private Sprite[] waveFrames;

        // 서버 AreaEffectProvider의 화상 주기(1초)에 맞춰 파동이 범위 끝까지 퍼진다.
        private const float PulseInterval = 1f;
        private const float FrameInterval = 0.1f;
        private static readonly (float Radius, float Alpha)[] Frames =
        {
            (0.30f, 0.65f),
            (0.50f, 0.90f),
            (0.70f, 1.00f),
            (0.85f, 0.95f),
            (0.97f, 0.80f),
            (1.00f, 0.55f)
        };

        private SpriteRenderer spriteRenderer;
        private Vector3 fullScale;
        private Color fullColor;
        private float cycleElapsed;
        private int currentFrame = -1;

        private void Start()
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
            if (waveFrames == null || waveFrames.Length != Frames.Length)
            {
                spriteRenderer.enabled = false;
                enabled = false;
                return;
            }

            // AuraRadiusScaler.Awake가 실제 화상 반경에 맞춰 스케일을 설정한다.
            fullScale = transform.localScale;
            fullColor = spriteRenderer.color;
            RenderFrame(0f);
        }

        private void Update()
        {
            cycleElapsed = Mathf.Repeat(cycleElapsed + Time.deltaTime, PulseInterval);
            RenderFrame(cycleElapsed);
        }

        private void RenderFrame(float phase)
        {
            float waveStart = PulseInterval - Frames.Length * FrameInterval;
            spriteRenderer.enabled = phase >= waveStart;
            if (!spriteRenderer.enabled)
            {
                currentFrame = -1;
                return;
            }

            int index = Mathf.Min(Mathf.FloorToInt((phase - waveStart) / FrameInterval), Frames.Length - 1);
            if (index == currentFrame)
            {
                return;
            }

            currentFrame = index;
            var frame = Frames[index];
            spriteRenderer.sprite = waveFrames[index];
            transform.localScale = new Vector3(fullScale.x * frame.Radius, fullScale.y * frame.Radius, fullScale.z);
            Color color = fullColor;
            color.a *= frame.Alpha;
            spriteRenderer.color = color;
        }
    }
}
