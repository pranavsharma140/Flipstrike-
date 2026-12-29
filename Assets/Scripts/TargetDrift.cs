using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace FlipStrike
{
    /// <summary>
    /// Smoothly drifts the moving bullseye target inside the safe center water zone
    /// so it never collides with the 4-corner HUD elements.
    /// Includes floating wake ripples, gentle breathing pulse, rotating sheen ring,
    /// and anticipation -> overshoot -> settle hit punch animation.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class TargetDrift : MonoBehaviour
    {
        [Header("Movement (Level 1 = Slow & Large)")]
        [SerializeField] private Vector2 driftRadius = new Vector2(455f, 180f);
        [SerializeField] private float speedX = 0.68f;
        [SerializeField] private float speedY = 1.36f;
        [SerializeField] private float idleBobAmount = 0.035f;
        [SerializeField] private float idleBobSpeed = 3.1f;

        [Header("Hit Detection")]
        [SerializeField] private float hitRadius = 155f;
        [SerializeField] private float forgivingPadding = 14f;

        [Header("Visual Juice")]
        [SerializeField] private RectTransform sheenRing;
        [SerializeField] private Image impactFlashRing;
        [SerializeField] private WaterController water;
        [SerializeField] private float wakeInterval = 0.85f;

        public RectTransform Rect { get; private set; }
        public float HitRadius => hitRadius + forgivingPadding;

        private float _elapsed;
        private float _wakeTimer;
        private float _punchScale = 1f;
        private Coroutine _punchRoutine;
        private Coroutine _flashRoutine;

        private void Awake()
        {
            Rect = GetComponent<RectTransform>();
        }

        public void ResetTarget()
        {
            _elapsed = 0f;
            _wakeTimer = 0.3f;
            _punchScale = 1f;
            if (Rect != null)
            {
                Rect.anchoredPosition = Vector2.zero;
                Rect.localScale = Vector3.one;
            }
            if (impactFlashRing != null)
            {
                Color c = impactFlashRing.color;
                impactFlashRing.color = new Color(c.r, c.g, c.b, 0f);
            }
        }

        public void ConfigureForLevel(float newSpeedX, float newSpeedY, float diameterPx)
        {
            speedX = newSpeedX;
            speedY = newSpeedY;
            hitRadius = diameterPx * 0.5f;

            // Keep target completely clear of the 4-corner HUD at every size
            float halfPad = diameterPx * 0.5f;
            driftRadius = new Vector2(
                Mathf.Clamp(620f - halfPad, 340f, 520f),
                Mathf.Clamp(335f - halfPad, 160f, 240f)
            );

            if (Rect != null)
            {
                Rect.sizeDelta = new Vector2(diameterPx, diameterPx);
            }
            if (sheenRing != null)
            {
                sheenRing.sizeDelta = new Vector2(diameterPx + 8f, diameterPx + 8f);
            }
            if (impactFlashRing != null)
            {
                impactFlashRing.rectTransform.sizeDelta = new Vector2(diameterPx + 12f, diameterPx + 12f);
            }
            Transform shadow = transform.Find("TargetShadow");
            if (shadow != null && shadow is RectTransform srt)
            {
                srt.sizeDelta = new Vector2(diameterPx + 26f, diameterPx + 26f);
            }
        }

        private void Update()
        {
            _elapsed += Time.deltaTime;

            // Smooth natural figure-8 drift with soft harmonic offset
            float x = Mathf.Sin(_elapsed * speedX) * driftRadius.x
                    + Mathf.Sin(_elapsed * speedX * 0.43f) * 34f;
            float y = Mathf.Sin(_elapsed * speedY) * driftRadius.y
                    + Mathf.Cos(_elapsed * speedY * 0.37f) * 18f;

            Rect.anchoredPosition = new Vector2(x, y);

            float idleScale = 1f + Mathf.Sin(_elapsed * idleBobSpeed) * idleBobAmount;
            Rect.localScale = Vector3.one * (idleScale * _punchScale);

            if (sheenRing != null)
            {
                sheenRing.Rotate(0f, 0f, -26f * Time.deltaTime);
            }

            // Gentle floating wake ripple in the water shader
            if (water != null)
            {
                _wakeTimer -= Time.deltaTime;
                if (_wakeTimer <= 0f)
                {
                    _wakeTimer = wakeInterval;
                    water.SpawnRippleLocal(Rect.anchoredPosition, 0.38f);
                }
            }
        }

        public void SetActiveTarget(bool visible)
        {
            gameObject.SetActive(visible);
        }

        public bool ContainsLocalPoint(Vector2 playfieldLocalPoint)
        {
            return Vector2.Distance(playfieldLocalPoint, Rect.anchoredPosition) <= HitRadius;
        }

        public void PlayHitPunch()
        {
            if (_punchRoutine != null) StopCoroutine(_punchRoutine);
            _punchRoutine = StartCoroutine(HitPunchRoutine());

            if (impactFlashRing != null)
            {
                if (_flashRoutine != null) StopCoroutine(_flashRoutine);
                _flashRoutine = StartCoroutine(ImpactFlashRoutine());
            }
        }

        private IEnumerator HitPunchRoutine()
        {
            // Anticipation squash -> overshoot pop -> smooth settle back
            float t = 0f;
            float dur = 0.40f;
            while (t < dur)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / dur);
                if (u < 0.18f)
                {
                    _punchScale = Mathf.Lerp(1f, 0.84f, u / 0.18f);
                }
                else
                {
                    float v = (u - 0.18f) / 0.82f;
                    _punchScale = Mathf.LerpUnclamped(0.84f, 1f, EaseOutBack(v));
                }
                yield return null;
            }
            _punchScale = 1f;
        }

        private IEnumerator ImpactFlashRoutine()
        {
            float t = 0f;
            float dur = 0.42f;
            RectTransform fr = impactFlashRing.rectTransform;
            while (t < dur)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / dur);
                float eased = 1f - Mathf.Pow(1f - u, 3f);
                fr.localScale = Vector3.one * Mathf.Lerp(1.0f, 1.55f, eased);
                impactFlashRing.color = new Color(1f, 0.90f, 0.35f, (1f - u) * 0.95f);
                yield return null;
            }
            fr.localScale = Vector3.one;
            impactFlashRing.color = new Color(1f, 0.90f, 0.35f, 0f);
        }

        private static float EaseOutBack(float x)
        {
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            return 1f + c3 * Mathf.Pow(x - 1f, 3f) + c1 * Mathf.Pow(x - 1f, 2f);
        }
    }
}
