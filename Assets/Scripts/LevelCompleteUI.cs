using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FlipStrike
{
    /// <summary>
    /// Controls the unified Sporty-Competitive Level Complete screen (Screen 2)
    /// across ALL 5 LEVELS (Levels 1 -> 2 -> 3 -> 4 -> 5 -> Champion!).
    /// Handles both Win and Time-Up endings cleanly with dynamic FlipSlots,
    /// dynamic progress track, single-pass countdown, and Next/Retry/Replay CTA.
    /// </summary>
    public class LevelCompleteUI : MonoBehaviour
    {
        [Header("Root & Panel")]
        [SerializeField] private GameObject root;
        [SerializeField] private RectTransform cardTransform;
        [SerializeField] private RectTransform trophyTransform;
        [SerializeField] private RectTransform sunburstTransform;
        [SerializeField] private Image headerBannerImg;
        [SerializeField] private Image statusPillBg;

        [Header("Texts")]
        [SerializeField] private TMP_Text statusText;
        [SerializeField] private TMP_Text flipsResultText;
        [SerializeField] private TMP_Text baseScoreText;
        [SerializeField] private TMP_Text timeBonusLabelText;
        [SerializeField] private TMP_Text timeBonusText;
        [SerializeField] private TMP_Text totalScoreText;
        [SerializeField] private TMP_Text nextLevelInfoText;
        [SerializeField] private TMP_Text getReadyText;

        [Header("Consistent Bottle Flip Slots (Size = 2+)")]
        [SerializeField] private FlipSlotUI[] resultFlipSlots;

        [Header("Action Button")]
        [SerializeField] private GameObject playAgainButtonObj;
        [SerializeField] private Button playAgainButton;
        [SerializeField] private FlipStrikeManager gameManager;

        [Header("Level 1-5 Progress Path")]
        [SerializeField] private Image[] levelNodes;
        [SerializeField] private Image progressFillBar;
        [SerializeField] private Image nextNodeGlow;
        [SerializeField] private Color doneColor = new Color(0.10f, 0.84f, 0.43f, 1f);
        [SerializeField] private Color nextColor = new Color(1f, 0.33f, 0.08f, 1f);
        [SerializeField] private Color lockedColor = new Color(0.20f, 0.30f, 0.44f, 0.95f);

        [Header("Audio")]
        [SerializeField] private ProceduralAudio sfx;

        private readonly List<FlipSlotUI> _activeResultSlots = new List<FlipSlotUI>();
        private RectTransform _leftStatRect;
        private TMP_Text _bannerTitleText;
        private TMP_Text _ctaLabelText;
        private int _pulsingNodeIndex = 1;
        private Coroutine _sequenceRoutine;
        private Coroutine _ambientRoutine;
        private Coroutine _ctaPulseRoutine;
        private Vector2 _trophyBasePos;

        private void Awake()
        {
            if (trophyTransform != null) _trophyBasePos = trophyTransform.anchoredPosition;
            if (playAgainButton != null)
            {
                playAgainButton.onClick.AddListener(HandleActionClick);
                _ctaLabelText = playAgainButton.GetComponentInChildren<TMP_Text>(true);
            }
            if (headerBannerImg != null)
            {
                _bannerTitleText = headerBannerImg.GetComponentInChildren<TMP_Text>(true);
            }
            if (resultFlipSlots != null)
            {
                for (int i = 0; i < resultFlipSlots.Length; i++)
                {
                    if (resultFlipSlots[i] != null) _activeResultSlots.Add(resultFlipSlots[i]);
                }
                if (_activeResultSlots.Count > 0)
                {
                    _leftStatRect = _activeResultSlots[0].transform.parent as RectTransform;
                }
            }
        }

        private void OnDestroy()
        {
            if (playAgainButton != null) playAgainButton.onClick.RemoveListener(HandleActionClick);
        }

        private void HandleActionClick()
        {
            if (gameManager != null) gameManager.ContinueFromComplete();
        }

        public void Hide()
        {
            if (_sequenceRoutine != null) StopCoroutine(_sequenceRoutine);
            if (_ambientRoutine != null) StopCoroutine(_ambientRoutine);
            if (_ctaPulseRoutine != null) StopCoroutine(_ctaPulseRoutine);
            _sequenceRoutine = null;
            _ambientRoutine = null;
            _ctaPulseRoutine = null;
            if (root != null) root.SetActive(false);
        }

        public void Show(
            int levelNumber,
            int totalLevels,
            int flipsDone,
            int flipsNeeded,
            int preBonusScore,
            int timeBonus,
            int bonusSeconds,
            bool completedAllFlips,
            bool allLevelsCleared,
            string nextInfo,
            string ctaLabel)
        {
            if (root != null) root.SetActive(true);

            if (_bannerTitleText != null)
            {
                _bannerTitleText.text = allLevelsCleared
                    ? "CHAMPION!"
                    : (completedAllFlips ? $"LEVEL {levelNumber} COMPLETE!" : "TIME'S UP!");
            }

            if (headerBannerImg != null)
            {
                headerBannerImg.color = completedAllFlips
                    ? Color.white
                    : new Color(0.75f, 0.88f, 1f, 1f);
            }

            if (statusPillBg != null)
            {
                statusPillBg.color = completedAllFlips
                    ? new Color(0.10f, 0.82f, 0.42f, 0.22f)
                    : new Color(1f, 0.62f, 0.14f, 0.20f);
            }

            if (statusText != null)
            {
                if (allLevelsCleared)
                    statusText.text = "ALL 5 LEVELS CLEARED — UNSTOPPABLE!";
                else if (completedAllFlips)
                    statusText.text = $"GREAT STRIKE — LEVEL {levelNumber} CLEARED";
                else
                    statusText.text = $"SO CLOSE — TRY LEVEL {levelNumber} AGAIN";

                statusText.color = completedAllFlips
                    ? new Color(0.32f, 1f, 0.64f, 1f)
                    : new Color(1f, 0.82f, 0.36f, 1f);
            }

            if (flipsResultText != null) flipsResultText.text = $"{flipsDone} / {flipsNeeded}";
            if (baseScoreText != null) baseScoreText.text = preBonusScore.ToString();
            if (timeBonusLabelText != null)
            {
                timeBonusLabelText.text = completedAllFlips
                    ? $"TIME BONUS  ({bonusSeconds}s × 10)"
                    : "TIME BONUS  (0s LEFT)";
            }
            if (timeBonusText != null) timeBonusText.text = timeBonus > 0 ? "+0" : "0";
            if (totalScoreText != null) totalScoreText.text = preBonusScore.ToString();
            if (nextLevelInfoText != null) nextLevelInfoText.text = nextInfo;
            if (_ctaLabelText != null) _ctaLabelText.text = ctaLabel;

            RebuildResultSlots(flipsNeeded);

            if (getReadyText != null)
            {
                getReadyText.text = "";
                getReadyText.gameObject.SetActive(true);
            }
            if (playAgainButtonObj != null)
            {
                playAgainButtonObj.SetActive(false);
                playAgainButtonObj.transform.localScale = Vector3.one;
            }

            int completedCount = completedAllFlips ? levelNumber : levelNumber - 1;
            float targetFill = Mathf.Clamp01((float)completedCount / Mathf.Max(1, totalLevels - 1));
            _pulsingNodeIndex = Mathf.Clamp(completedCount, 0, (levelNodes != null ? levelNodes.Length - 1 : 0));
            UpdateProgressNodes(completedCount, completedAllFlips);

            if (_sequenceRoutine != null) StopCoroutine(_sequenceRoutine);
            _sequenceRoutine = StartCoroutine(PlayCompleteSequence(flipsDone, preBonusScore, timeBonus, targetFill));

            if (_ambientRoutine != null) StopCoroutine(_ambientRoutine);
            _ambientRoutine = StartCoroutine(AnimateAmbient());
        }

        private void RebuildResultSlots(int needed)
        {
            if (_activeResultSlots.Count == 0 || _leftStatRect == null) return;

            FlipSlotUI template = _activeResultSlots[0];
            while (_activeResultSlots.Count < needed)
            {
                FlipSlotUI extra = Instantiate(template, _leftStatRect);
                extra.name = $"ResultSlot_{_activeResultSlots.Count + 1}";
                _activeResultSlots.Add(extra);
            }

            float slotSize = needed <= 2 ? 84f : (needed <= 4 ? 64f : 50f);
            float spacing = needed <= 2 ? 98f : (needed <= 4 ? 72f : 54f);
            float startX = needed <= 2 ? -152f : (needed <= 4 ? -198f : -212f);

            for (int i = 0; i < _activeResultSlots.Count; i++)
            {
                bool active = i < needed;
                _activeResultSlots[i].gameObject.SetActive(active);
                if (!active) continue;

                RectTransform rt = _activeResultSlots[i].GetComponent<RectTransform>();
                rt.sizeDelta = new Vector2(slotSize, slotSize);
                rt.anchoredPosition = new Vector2(startX + i * spacing, -14f);
                _activeResultSlots[i].SetFilled(false, false);
            }

            if (flipsResultText != null)
            {
                flipsResultText.rectTransform.anchoredPosition = new Vector2(needed >= 5 ? 168f : 148f, -14f);
                flipsResultText.fontSize = needed >= 5 ? 56f : 64f;
            }
        }

        private void UpdateProgressNodes(int completedCount, bool completedAllFlips)
        {
            if (levelNodes == null) return;
            for (int i = 0; i < levelNodes.Length; i++)
            {
                if (levelNodes[i] == null) continue;
                levelNodes[i].rectTransform.localScale = Vector3.one;
                if (i < completedCount) levelNodes[i].color = doneColor;
                else if (i == completedCount) levelNodes[i].color = nextColor;
                else levelNodes[i].color = lockedColor;

                // Update label beneath each node if present
                Transform parent = levelNodes[i].transform.parent;
                if (parent != null)
                {
                    Transform lblTr = parent.Find($"Lbl_{i + 1}");
                    if (lblTr != null)
                    {
                        TMP_Text lbl = lblTr.GetComponent<TMP_Text>();
                        if (lbl != null)
                        {
                            if (i < completedCount)
                            {
                                lbl.text = $"L{i + 1} • DONE";
                                lbl.color = doneColor;
                            }
                            else if (i == completedCount)
                            {
                                lbl.text = completedAllFlips ? $"L{i + 1} • NEXT" : $"L{i + 1} • RETRY";
                                lbl.color = nextColor;
                            }
                            else
                            {
                                lbl.text = $"L{i + 1} • LOCKED";
                                lbl.color = new Color(0.65f, 0.76f, 0.88f, 0.60f);
                            }
                        }
                    }
                }
            }

            if (nextNodeGlow != null && levelNodes.Length > 0)
            {
                int glowIdx = Mathf.Clamp(completedCount, 0, levelNodes.Length - 1);
                nextNodeGlow.gameObject.SetActive(completedCount < levelNodes.Length);
                nextNodeGlow.rectTransform.anchoredPosition = levelNodes[glowIdx].rectTransform.anchoredPosition;
            }
            if (progressFillBar != null) progressFillBar.fillAmount = 0f;
        }

        private IEnumerator PlayCompleteSequence(int flipsDone, int preBonusScore, int timeBonus, float targetFill)
        {
            if (cardTransform != null)
            {
                cardTransform.localScale = Vector3.one * 0.72f;
                float t = 0f;
                float dur = 0.38f;
                while (t < dur)
                {
                    t += Time.deltaTime;
                    float u = Mathf.Clamp01(t / dur);
                    cardTransform.localScale = Vector3.one * Mathf.LerpUnclamped(0.72f, 1f, EaseOutBack(u));
                    yield return null;
                }
                cardTransform.localScale = Vector3.one;
            }

            for (int i = 0; i < _activeResultSlots.Count; i++)
            {
                if (!_activeResultSlots[i].gameObject.activeSelf) continue;
                bool earned = i < flipsDone;
                _activeResultSlots[i].SetFilled(earned, earned);
                if (earned && sfx != null) sfx.PlayCue();
                yield return new WaitForSeconds(0.11f);
            }

            if (progressFillBar != null)
            {
                float t = 0f;
                float dur = 0.45f;
                while (t < dur)
                {
                    t += Time.deltaTime;
                    float u = Mathf.Clamp01(t / dur);
                    progressFillBar.fillAmount = Mathf.Lerp(0f, targetFill, 1f - Mathf.Pow(1f - u, 3f));
                    yield return null;
                }
                progressFillBar.fillAmount = targetFill;
            }

            if (timeBonus > 0)
            {
                float t = 0f;
                float dur = 0.80f;
                while (t < dur)
                {
                    t += Time.deltaTime;
                    float u = Mathf.Clamp01(t / dur);
                    float eased = 1f - Mathf.Pow(1f - u, 3f);
                    int curBonus = Mathf.RoundToInt(Mathf.Lerp(0f, timeBonus, eased));
                    if (timeBonusText != null) timeBonusText.text = $"+{curBonus}";
                    if (totalScoreText != null) totalScoreText.text = (preBonusScore + curBonus).ToString();
                    yield return null;
                }
            }
            if (timeBonusText != null) timeBonusText.text = timeBonus > 0 ? $"+{timeBonus}" : "0";
            if (totalScoreText != null) totalScoreText.text = (preBonusScore + timeBonus).ToString();

            // Short SINGLE-PASS countdown cue -> action button
            string[] cues = { "GET READY!", "3", "2", "1" };
            for (int i = 0; i < cues.Length; i++)
            {
                if (getReadyText != null)
                {
                    getReadyText.text = cues[i];
                    if (sfx != null) sfx.PlayCue();
                    float t = 0f;
                    float dur = i == 0 ? 0.58f : 0.36f;
                    while (t < dur)
                    {
                        t += Time.deltaTime;
                        float u = Mathf.Clamp01(t / dur);
                        float s = u < 0.28f
                            ? Mathf.LerpUnclamped(0.68f, 1.18f, EaseOutBack(u / 0.28f))
                            : Mathf.Lerp(1.18f, 1f, (u - 0.28f) / 0.72f);
                        getReadyText.transform.localScale = Vector3.one * s;
                        yield return null;
                    }
                }
            }

            if (getReadyText != null) getReadyText.gameObject.SetActive(false);
            if (playAgainButtonObj != null)
            {
                playAgainButtonObj.SetActive(true);
                yield return StartCoroutine(PopScale(playAgainButtonObj.transform, 0.28f, 1.0f));
                if (_ctaPulseRoutine != null) StopCoroutine(_ctaPulseRoutine);
                _ctaPulseRoutine = StartCoroutine(PulseCTA());
            }
        }

        private IEnumerator PopScale(Transform tr, float duration, float targetScale)
        {
            float t = 0f;
            while (t < duration)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / duration);
                tr.localScale = Vector3.one * Mathf.LerpUnclamped(0.4f, targetScale, EaseOutBack(u));
                yield return null;
            }
            tr.localScale = Vector3.one * targetScale;
        }

        private IEnumerator AnimateAmbient()
        {
            float t = 0f;
            while (true)
            {
                t += Time.deltaTime;
                if (sunburstTransform != null)
                {
                    sunburstTransform.Rotate(0f, 0f, -12f * Time.deltaTime);
                }
                if (trophyTransform != null)
                {
                    trophyTransform.anchoredPosition = _trophyBasePos + new Vector2(0f, Mathf.Sin(t * 2.4f) * 5f);
                }
                if (levelNodes != null && _pulsingNodeIndex < levelNodes.Length && levelNodes[_pulsingNodeIndex] != null)
                {
                    levelNodes[_pulsingNodeIndex].rectTransform.localScale = Vector3.one * (1f + Mathf.Sin(t * 4.5f) * 0.08f);
                }
                if (nextNodeGlow != null && nextNodeGlow.gameObject.activeSelf)
                {
                    float ga = 0.30f + 0.24f * Mathf.Sin(t * 4.5f);
                    nextNodeGlow.color = new Color(1f, 0.42f, 0.12f, ga);
                }
                yield return null;
            }
        }

        private IEnumerator PulseCTA()
        {
            if (playAgainButtonObj == null) yield break;
            RectTransform rt = playAgainButtonObj.GetComponent<RectTransform>();
            float t = 0f;
            while (true)
            {
                t += Time.deltaTime;
                rt.localScale = Vector3.one * (1f + Mathf.Sin(t * 3.8f) * 0.028f);
                yield return null;
            }
        }

        private static float EaseOutBack(float x)
        {
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            return 1f + c3 * Mathf.Pow(x - 1f, 3f) + c1 * Mathf.Pow(x - 1f, 2f);
        }
    }
}
