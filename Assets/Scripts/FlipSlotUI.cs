using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace FlipStrike
{
    /// <summary>
    /// Visual bottle slot badge for correct flips progress (empty outline -> emerald filled pop).
    /// </summary>
    public class FlipSlotUI : MonoBehaviour
    {
        [SerializeField] private Image backgroundCircle;
        [SerializeField] private Image glowRing;
        [SerializeField] private Image iconImage;
        [SerializeField] private Color emptyBgColor = new Color(0.06f, 0.16f, 0.30f, 0.65f);
        [SerializeField] private Color filledBgColor = new Color(0.14f, 0.82f, 0.44f, 1f);
        [SerializeField] private Color emptyIconColor = new Color(1f, 1f, 1f, 0.32f);
        [SerializeField] private Color filledIconColor = Color.white;

        private Coroutine _popRoutine;

        public void SetFilled(bool filled, bool animate)
        {
            if (backgroundCircle != null) backgroundCircle.color = filled ? filledBgColor : emptyBgColor;
            if (iconImage != null) iconImage.color = filled ? filledIconColor : emptyIconColor;

            if (glowRing != null)
            {
                glowRing.color = filled
                    ? new Color(0.28f, 1f, 0.58f, 0.85f)
                    : new Color(1f, 1f, 1f, 0.28f);
            }

            if (animate && filled)
            {
                if (_popRoutine != null) StopCoroutine(_popRoutine);
                _popRoutine = StartCoroutine(PopFill());
            }
            else
            {
                transform.localScale = Vector3.one;
            }
        }

        private IEnumerator PopFill()
        {
            float t = 0f;
            float dur = 0.42f;
            while (t < dur)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / dur);
                const float c1 = 1.70158f;
                const float c3 = c1 + 1f;
                float eased = 1f + c3 * Mathf.Pow(u - 1f, 3f) + c1 * Mathf.Pow(u - 1f, 2f);
                transform.localScale = Vector3.one * Mathf.LerpUnclamped(0.55f, 1.0f, eased);
                yield return null;
            }
            transform.localScale = Vector3.one;
        }
    }
}
