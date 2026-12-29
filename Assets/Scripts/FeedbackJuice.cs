using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FlipStrike
{
    /// <summary>
    /// Sporty visual feedback & juice controller:
    /// - Double shockwave ripple rings at impact point
    /// - Procedural UI splash droplets (gold+aqua burst on hit, crisp aqua burst on miss)
    /// - "+100", "STREAK x2!", and "MISS" floating popups with EaseOutBack
    /// - Celebratory confetti burst on Level Complete (2/2 flips)
    /// - Brief non-punishing micro-shake on miss
    /// </summary>
    public class FeedbackJuice : MonoBehaviour
    {
        [Header("Containers")]
        [SerializeField] private RectTransform effectsLayer;
        [SerializeField] private RectTransform shakeContainer;

        [Header("Prefabs")]
        [SerializeField] private Image ripplePrefab;
        [SerializeField] private Image dropletPrefab;
        [SerializeField] private TMP_Text popupPrefab;

        [Header("Palette")]
        [SerializeField] private Color hitGold = new Color(1f, 0.90f, 0.18f, 1f);
        [SerializeField] private Color hitOrange = new Color(1f, 0.42f, 0.08f, 1f);
        [SerializeField] private Color hitAqua = new Color(0.45f, 0.96f, 1f, 1f);
        [SerializeField] private Color missAqua = new Color(0.84f, 0.98f, 1f, 0.96f);
        [SerializeField] private Color winGreen = new Color(0.14f, 0.90f, 0.48f, 1f);

        private Coroutine _shakeRoutine;
        private Vector2 _shakeBasePos;

        private void Awake()
        {
            if (shakeContainer != null) _shakeBasePos = shakeContainer.anchoredPosition;
        }

        public void PlayHitFeedback(Vector2 localPos, string scoreLabel, int streak)
        {
            SpawnRipple(localPos, hitGold, 410f, 0.60f);
            SpawnRipple(localPos, Color.white, 280f, 0.42f);
            SpawnDropletBurst(localPos, 22, 210f, 410f, 0.60f, new[] { hitGold, Color.white, hitAqua, hitOrange }, 19f);

            SpawnPopup(localPos + new Vector2(0f, 42f), scoreLabel, hitGold, 1.62f, 0.96f);
            if (streak >= 2)
            {
                SpawnPopup(localPos + new Vector2(0f, 128f), $"STREAK x{streak}!", hitOrange, 1.12f, 1.05f);
            }

            if (shakeContainer != null)
            {
                if (_shakeRoutine != null) StopCoroutine(_shakeRoutine);
                _shakeRoutine = StartCoroutine(MicroShake(0.12f, 7f));
            }
        }

        public void PlayMissFeedback(Vector2 localPos)
        {
            SpawnRipple(localPos, missAqua, 175f, 0.40f);
            SpawnDropletBurst(localPos, 10, 90f, 195f, 0.42f, new[] { missAqua, Color.white }, 11f);
            SpawnPopup(localPos + new Vector2(0f, 22f), "MISS", Color.white, 0.92f, 0.56f);

            if (shakeContainer != null)
            {
                if (_shakeRoutine != null) StopCoroutine(_shakeRoutine);
                _shakeRoutine = StartCoroutine(MicroShake(0.16f, 10f));
            }
        }

        public void PlayLevelWinCelebration()
        {
            Color[] colors = { hitGold, hitOrange, winGreen, hitAqua, Color.white };
            SpawnDropletBurst(new Vector2(-420f, 140f), 26, 260f, 560f, 1.25f, colors, 20f);
            SpawnDropletBurst(new Vector2(420f, 140f), 26, 260f, 560f, 1.25f, colors, 20f);
        }

        private void SpawnRipple(Vector2 localPos, Color color, float endSize, float duration)
        {
            if (ripplePrefab == null || effectsLayer == null) return;
            Image ring = Instantiate(ripplePrefab, effectsLayer);
            RectTransform rt = ring.rectTransform;
            rt.anchoredPosition = localPos;
            rt.sizeDelta = new Vector2(36f, 36f);
            ring.color = color;
            StartCoroutine(AnimateRipple(ring, endSize, duration));
        }

        private IEnumerator AnimateRipple(Image ring, float endSize, float duration)
        {
            RectTransform rt = ring.rectTransform;
            Color startCol = ring.color;
            float t = 0f;
            while (t < duration)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / duration);
                float eased = 1f - Mathf.Pow(1f - u, 3f);
                float size = Mathf.Lerp(36f, endSize, eased);
                rt.sizeDelta = new Vector2(size, size);
                ring.color = new Color(startCol.r, startCol.g, startCol.b, startCol.a * (1f - u));
                yield return null;
            }
            Destroy(ring.gameObject);
        }

        private void SpawnDropletBurst(Vector2 origin, int count, float minSpeed, float maxSpeed, float duration, Color[] palette, float baseSize)
        {
            if (dropletPrefab == null || effectsLayer == null) return;
            for (int i = 0; i < count; i++)
            {
                Image drop = Instantiate(dropletPrefab, effectsLayer);
                float angle = (i * (360f / count) + Random.Range(-14f, 14f)) * Mathf.Deg2Rad;
                float speed = Random.Range(minSpeed, maxSpeed);
                Vector2 dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                float size = Random.Range(baseSize * 0.55f, baseSize * 1.25f);
                drop.rectTransform.anchoredPosition = origin;
                drop.rectTransform.sizeDelta = new Vector2(size, size);
                drop.color = palette[Random.Range(0, palette.Length)];
                StartCoroutine(AnimateDroplet(drop, origin, dir * speed, duration * Random.Range(0.75f, 1.15f)));
            }
        }

        private IEnumerator AnimateDroplet(Image drop, Vector2 startPos, Vector2 velocity, float duration)
        {
            RectTransform rt = drop.rectTransform;
            Color col = drop.color;
            float t = 0f;
            while (t < duration)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / duration);
                float drag = 1f - Mathf.Pow(1f - u, 2.5f);
                rt.anchoredPosition = startPos + velocity * (drag * 0.65f) + new Vector2(0f, -110f * u * u);
                rt.localScale = Vector3.one * Mathf.Lerp(1f, 0.2f, u);
                drop.color = new Color(col.r, col.g, col.b, col.a * (1f - u));
                yield return null;
            }
            Destroy(drop.gameObject);
        }

        private void SpawnPopup(Vector2 localPos, string text, Color color, float peakScale, float duration)
        {
            if (popupPrefab == null || effectsLayer == null) return;
            TMP_Text pop = Instantiate(popupPrefab, effectsLayer);
            pop.text = text;
            pop.color = color;

            // Crisp sporty WHITE border for colored popups (+100 gold, STREAK orange), deep navy border for white MISS
            Material mat = pop.fontMaterial; // Creates per-instance material safely
            bool isWhiteText = color.r > 0.92f && color.g > 0.92f && color.b > 0.92f;
            Color borderBase = isWhiteText ? new Color(0.02f, 0.09f, 0.22f, 1f) : Color.white;
            Color shadowBase = new Color(0.01f, 0.05f, 0.14f, 0.88f);
            if (mat != null)
            {
                mat.EnableKeyword("OUTLINE_ON");
                mat.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.24f);
                mat.SetFloat(ShaderUtilities.ID_OutlineSoftness, 0.06f);
                mat.SetColor(ShaderUtilities.ID_OutlineColor, borderBase);

                mat.EnableKeyword("UNDERLAY_ON");
                mat.SetColor(ShaderUtilities.ID_UnderlayColor, shadowBase);
                mat.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, 0.50f);
                mat.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -0.60f);
                mat.SetFloat(ShaderUtilities.ID_UnderlayDilate, 0.40f);
                mat.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0.25f);
            }

            RectTransform rt = pop.rectTransform;
            rt.anchoredPosition = localPos;
            rt.localScale = Vector3.zero;
            StartCoroutine(AnimatePopup(pop, mat, localPos, peakScale, duration, borderBase, shadowBase));
        }

        private IEnumerator AnimatePopup(TMP_Text pop, Material mat, Vector2 startPos, float peakScale, float duration, Color borderBase, Color shadowBase)
        {
            RectTransform rt = pop.rectTransform;
            Color col = pop.color;
            float t = 0f;
            while (t < duration)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / duration);
                float scale = u < 0.24f
                    ? Mathf.LerpUnclamped(0f, peakScale, EaseOutBack(u / 0.24f))
                    : Mathf.Lerp(peakScale, peakScale * 0.90f, (u - 0.24f) / 0.76f);
                rt.localScale = Vector3.one * scale;
                rt.anchoredPosition = startPos + new Vector2(0f, 108f * (1f - Mathf.Pow(1f - u, 2.2f)));

                float alpha = u > 0.62f ? 1f - ((u - 0.62f) / 0.38f) : 1f;
                pop.color = new Color(col.r, col.g, col.b, alpha);
                if (mat != null)
                {
                    mat.SetColor(ShaderUtilities.ID_OutlineColor, new Color(borderBase.r, borderBase.g, borderBase.b, alpha));
                    mat.SetColor(ShaderUtilities.ID_UnderlayColor, new Color(shadowBase.r, shadowBase.g, shadowBase.b, shadowBase.a * alpha));
                }
                yield return null;
            }
            if (mat != null) Destroy(mat);
            Destroy(pop.gameObject);
        }

        private IEnumerator MicroShake(float duration, float amplitude)
        {
            float t = 0f;
            while (t < duration)
            {
                t += Time.deltaTime;
                float decay = 1f - (t / duration);
                Vector2 offset = Random.insideUnitCircle * (amplitude * decay);
                shakeContainer.anchoredPosition = _shakeBasePos + offset;
                yield return null;
            }
            shakeContainer.anchoredPosition = _shakeBasePos;
        }

        private static float EaseOutBack(float x)
        {
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            return 1f + c3 * Mathf.Pow(x - 1f, 3f) + c1 * Mathf.Pow(x - 1f, 2f);
        }
    }
}
