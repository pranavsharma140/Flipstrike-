using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace FlipStrike
{
    public enum GameState
    {
        Ready,
        Playing,
        LevelComplete
    }

    [System.Serializable]
    public struct LevelConfig
    {
        public int levelNumber;
        public int flipsNeeded;
        public float duration;
        public float speedX;
        public float speedY;
        public float targetDiameter;
        public string hint;

        public LevelConfig(int num, int flips, float dur, float sx, float sy, float diam, string hintText)
        {
            levelNumber = num;
            flipsNeeded = flips;
            duration = dur;
            speedX = sx;
            speedY = sy;
            targetDiameter = diam;
            hint = hintText;
        }
    }

    /// <summary>
    /// Full 5-Level Flip Strike arcade state machine (exact rules from Flip Strike PDF table).
    /// Starts cleanly at Level 1 / 5. Clearing a level advances to Levels 2 -> 3 -> 4 -> 5!
    /// Toggle "level1OnlyMode" ON anytime to lock strictly to Level 1 replay for interview capture.
    /// </summary>
    public class FlipStrikeManager : MonoBehaviour
    {
        [Header("Mode")]
        [SerializeField] private bool level1OnlyMode = false;

        [Header("Scoring Rules")]
        [SerializeField] private int pointsPerFlip = 100;
        [SerializeField] private int timeBonusPerSecond = 10;
        [SerializeField] private float warningThresholdSeconds = 10f;
        [SerializeField] private float completeDelaySeconds = 0.72f;

        [Header("Gameplay HUD (Screen 1)")]
        [SerializeField] private GameObject gameplayHudRoot;
        [SerializeField] private TMP_Text levelText;
        [SerializeField] private TMP_Text timerText;
        [SerializeField] private TMP_Text scoreText;
        [SerializeField] private TMP_Text flipCountText;
        [SerializeField] private FlipSlotUI[] flipSlots; // Initial 2 slots baked in scene
        [SerializeField] private RectTransform timerBadge;
        [SerializeField] private Image timerBadgeBg;
        [SerializeField] private Image timerAccentBar;
        [SerializeField] private RectTransform scoreBadge;

        [Header("Timer Colors")]
        [SerializeField] private Color normalTimerTextColor = Color.white;
        [SerializeField] private Color warningTimerTextColor = new Color(1f, 0.30f, 0.34f, 1f);
        [SerializeField] private Color normalTimerBgColor = Color.white;
        [SerializeField] private Color warningTimerBgColor = new Color(1f, 0.38f, 0.36f, 1f);

        [Header("System References")]
        [SerializeField] private TargetDrift target;
        [SerializeField] private FeedbackJuice juice;
        [SerializeField] private WaterController water;
        [SerializeField] private ProceduralAudio sfx;
        [SerializeField] private LevelCompleteUI levelCompleteUI;

        [Header("Audio / VFX Hooks")]
        public UnityEvent onGameStart;
        public UnityEvent onCorrectFlip;
        public UnityEvent onMissFlip;
        public UnityEvent onWarningTick;
        public UnityEvent<bool> onLevelComplete;

        public GameState State { get; private set; } = GameState.Ready;
        public int CurrentLevelIndex { get; private set; } // 0..4
        public int FlipsDone { get; private set; }
        public int LevelFlipsScore { get; private set; }
        public int TotalScore { get; private set; }
        public int Streak { get; private set; }
        public float TimeRemaining { get; private set; }
        public bool LastLevelWon { get; private set; }

        // Exact Flip Strike PDF Levels 1-5 table
        private static readonly LevelConfig[] Levels =
        {
            new LevelConfig(1, 2, 30f, 0.68f, 1.36f, 310f, "LARGE TARGET  •  SLOW DRIFT"),
            new LevelConfig(2, 3, 30f, 0.94f, 1.82f, 266f, "FASTER & SMALLER TARGET"),
            new LevelConfig(3, 4, 30f, 1.20f, 2.28f, 228f, "MEDIUM-FAST  •  MEDIUM TARGET"),
            new LevelConfig(4, 5, 30f, 1.48f, 2.74f, 196f, "FAST SPEED  •  TIGHT TARGET"),
            new LevelConfig(5, 6, 30f, 1.78f, 3.22f, 168f, "FINAL STAGE  •  VERY FAST & SMALL")
        };

        private readonly List<FlipSlotUI> _activeHudSlots = new List<FlipSlotUI>();
        private RectTransform _flipsBadgeRect;
        private float _displayedScore;
        private int _lastDisplayedSecond = -1;
        private Coroutine _transitionRoutine;
        private Coroutine _timerPulseRoutine;
        private Coroutine _scorePulseRoutine;

        private void Awake()
        {
            if (flipSlots != null)
            {
                for (int i = 0; i < flipSlots.Length; i++)
                {
                    if (flipSlots[i] != null) _activeHudSlots.Add(flipSlots[i]);
                }
                if (_activeHudSlots.Count > 0)
                {
                    _flipsBadgeRect = _activeHudSlots[0].transform.parent as RectTransform;
                }
            }
        }

        private void Start()
        {
            Application.targetFrameRate = 60;
            TotalScore = 0;
            StartLevel(0);
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Space))
            {
                if (State == GameState.Ready)
                {
                    TotalScore = 0;
                    StartLevel(0);
                    return;
                }
                if (State == GameState.LevelComplete)
                {
                    ContinueFromComplete();
                    return;
                }
            }

            if (State != GameState.Playing)
            {
                if (gameplayHudRoot != null && gameplayHudRoot.activeSelf) UpdateScoreRollUp();
                return;
            }

            UpdateTimer();
            UpdateScoreRollUp();
        }

        public void StartLevel1()
        {
            TotalScore = 0;
            StartLevel(0);
        }

        public void ContinueFromComplete()
        {
            if (level1OnlyMode)
            {
                TotalScore = 0;
                StartLevel(0);
                return;
            }

            if (LastLevelWon)
            {
                if (CurrentLevelIndex + 1 < Levels.Length)
                {
                    StartLevel(CurrentLevelIndex + 1);
                }
                else
                {
                    // Beat all 5 levels -> restart championship run
                    TotalScore = 0;
                    StartLevel(0);
                }
            }
            else
            {
                // Time ran out -> retry same level cleanly
                StartLevel(CurrentLevelIndex);
            }
        }

        public void StartLevel(int levelIndex)
        {
            if (_transitionRoutine != null)
            {
                StopCoroutine(_transitionRoutine);
                _transitionRoutine = null;
            }
            if (_timerPulseRoutine != null) StopCoroutine(_timerPulseRoutine);
            if (_scorePulseRoutine != null) StopCoroutine(_scorePulseRoutine);

            CurrentLevelIndex = Mathf.Clamp(levelIndex, 0, Levels.Length - 1);
            LevelConfig cfg = Levels[CurrentLevelIndex];

            State = GameState.Playing;
            FlipsDone = 0;
            LevelFlipsScore = 0;
            Streak = 0;
            LastLevelWon = false;
            _displayedScore = TotalScore;
            TimeRemaining = cfg.duration;
            _lastDisplayedSecond = Mathf.CeilToInt(cfg.duration);

            if (gameplayHudRoot != null) gameplayHudRoot.SetActive(true);
            if (levelCompleteUI != null) levelCompleteUI.Hide();
            if (target != null)
            {
                target.ConfigureForLevel(cfg.speedX, cfg.speedY, cfg.targetDiameter);
                target.ResetTarget();
                target.SetActiveTarget(true);
            }

            RebuildHudFlipSlots(cfg.flipsNeeded);

            if (levelText != null) levelText.text = $"LEVEL {cfg.levelNumber} / {Levels.Length}";
            if (scoreText != null) scoreText.text = TotalScore.ToString();
            if (flipCountText != null) flipCountText.text = $"0 / {cfg.flipsNeeded}";
            if (timerText != null)
            {
                timerText.text = _lastDisplayedSecond.ToString();
                timerText.color = normalTimerTextColor;
            }
            if (timerBadge != null) timerBadge.localScale = Vector3.one;
            if (timerBadgeBg != null) timerBadgeBg.color = normalTimerBgColor;
            if (timerAccentBar != null) timerAccentBar.color = Color.white;
            if (scoreBadge != null) scoreBadge.localScale = Vector3.one;

            if (sfx != null) sfx.PlayStart();
            onGameStart?.Invoke();
        }

        private void RebuildHudFlipSlots(int needed)
        {
            if (_activeHudSlots.Count == 0 || _flipsBadgeRect == null) return;

            FlipSlotUI template = _activeHudSlots[0];
            while (_activeHudSlots.Count < needed)
            {
                FlipSlotUI extra = Instantiate(template, _flipsBadgeRect);
                extra.name = $"FlipSlot_{_activeHudSlots.Count + 1}";
                _activeHudSlots.Add(extra);
            }

            // Dynamically widen the Flips badge smoothly so 2–6 upright bottle icons never crowd
            float slotSize = needed <= 3 ? 86f : (needed <= 4 ? 76f : 66f);
            float spacing = needed <= 3 ? 102f : (needed <= 4 ? 88f : 76f);
            float slotsWidth = needed * spacing;
            float badgeWidth = Mathf.Max(436f, slotsWidth + 230f);
            _flipsBadgeRect.sizeDelta = new Vector2(badgeWidth, _flipsBadgeRect.sizeDelta.y);

            Transform accent = _flipsBadgeRect.Find("TopAccentBar");
            if (accent != null && accent is RectTransform art)
            {
                art.sizeDelta = new Vector2(badgeWidth - 44f, art.sizeDelta.y);
            }

            for (int i = 0; i < _activeHudSlots.Count; i++)
            {
                bool active = i < needed;
                _activeHudSlots[i].gameObject.SetActive(active);
                if (!active) continue;

                RectTransform rt = _activeHudSlots[i].GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0f, 0.5f);
                rt.anchorMax = new Vector2(0f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = new Vector2(slotSize, slotSize);
                rt.anchoredPosition = new Vector2(58f + i * spacing, -4f);
                _activeHudSlots[i].SetFilled(false, false);
            }

            // Anchor FLIPS label + count cleanly to the right side of the dynamic badge
            if (flipCountText != null)
            {
                float rightStart = (slotsWidth + 36f) / badgeWidth;
                rightStart = Mathf.Clamp(rightStart, 0.50f, 0.72f);
                flipCountText.rectTransform.anchorMin = new Vector2(rightStart, 0.08f);
                flipCountText.rectTransform.anchorMax = new Vector2(0.97f, 0.68f);
                flipCountText.rectTransform.offsetMin = Vector2.zero;
                flipCountText.rectTransform.offsetMax = Vector2.zero;

                Transform lbl = _flipsBadgeRect.Find("FlipsLabel");
                if (lbl != null && lbl is RectTransform lrt)
                {
                    lrt.anchorMin = new Vector2(rightStart, 0.68f);
                    lrt.anchorMax = new Vector2(0.97f, 0.90f);
                    lrt.offsetMin = Vector2.zero;
                    lrt.offsetMax = Vector2.zero;
                }
            }
        }

        public void RegisterHit(Vector2 localClickPos)
        {
            if (State != GameState.Playing) return;
            LevelConfig cfg = Levels[CurrentLevelIndex];
            if (FlipsDone >= cfg.flipsNeeded) return;

            FlipsDone++;
            Streak++;
            LevelFlipsScore += pointsPerFlip;
            TotalScore += pointsPerFlip;

            if (flipCountText != null) flipCountText.text = $"{FlipsDone} / {cfg.flipsNeeded}";
            if (FlipsDone - 1 < _activeHudSlots.Count && _activeHudSlots[FlipsDone - 1] != null)
            {
                _activeHudSlots[FlipsDone - 1].SetFilled(true, true);
            }

            if (_scorePulseRoutine != null) StopCoroutine(_scorePulseRoutine);
            _scorePulseRoutine = StartCoroutine(PulseRect(scoreBadge, 1.18f, 0.30f));

            if (target != null) target.PlayHitPunch();
            if (water != null)
            {
                water.SpawnRippleLocal(localClickPos, 1.75f);
                water.TriggerHitFlash(new Color(1f, 0.85f, 0.28f, 1f), 0.16f);
            }
            if (juice != null) juice.PlayHitFeedback(localClickPos, $"+{pointsPerFlip}", Streak);
            if (sfx != null) sfx.PlayHit(Streak);

            onCorrectFlip?.Invoke();

            if (FlipsDone >= cfg.flipsNeeded)
            {
                _transitionRoutine = StartCoroutine(FinishLevelAfterDelay(true));
            }
        }

        public void RegisterMiss(Vector2 localClickPos)
        {
            if (State != GameState.Playing) return;

            Streak = 0;
            if (water != null) water.SpawnRippleLocal(localClickPos, 0.95f);
            if (juice != null) juice.PlayMissFeedback(localClickPos);
            if (sfx != null) sfx.PlayMiss();

            onMissFlip?.Invoke();
        }

        private void UpdateTimer()
        {
            LevelConfig cfg = Levels[CurrentLevelIndex];
            if (FlipsDone >= cfg.flipsNeeded) return;

            TimeRemaining = Mathf.Max(0f, TimeRemaining - Time.deltaTime);
            int sec = Mathf.CeilToInt(TimeRemaining);

            if (sec != _lastDisplayedSecond)
            {
                _lastDisplayedSecond = sec;
                if (timerText != null) timerText.text = sec.ToString();

                bool isWarning = sec <= warningThresholdSeconds && sec > 0;
                if (timerText != null) timerText.color = isWarning ? warningTimerTextColor : normalTimerTextColor;
                if (timerBadgeBg != null) timerBadgeBg.color = isWarning ? warningTimerBgColor : normalTimerBgColor;
                if (timerAccentBar != null) timerAccentBar.color = isWarning ? new Color(1f, 0.24f, 0.28f, 1f) : Color.white;

                if (isWarning)
                {
                    if (_timerPulseRoutine != null) StopCoroutine(_timerPulseRoutine);
                    _timerPulseRoutine = StartCoroutine(PulseRect(timerBadge, 1.18f, 0.30f));
                    if (sfx != null) sfx.PlayTick();
                    onWarningTick?.Invoke();
                }
            }

            if (TimeRemaining <= 0f)
            {
                _transitionRoutine = StartCoroutine(FinishLevelAfterDelay(false));
            }
        }

        private void UpdateScoreRollUp()
        {
            if (_displayedScore < TotalScore)
            {
                _displayedScore = Mathf.MoveTowards(_displayedScore, TotalScore, 520f * Time.deltaTime);
                if (scoreText != null) scoreText.text = Mathf.RoundToInt(_displayedScore).ToString();
            }
        }

        private IEnumerator FinishLevelAfterDelay(bool completedAllFlips)
        {
            State = GameState.LevelComplete;
            LastLevelWon = completedAllFlips;
            yield return new WaitForSeconds(completedAllFlips ? completeDelaySeconds : 0.25f);

            LevelConfig cfg = Levels[CurrentLevelIndex];
            int bonusSeconds = completedAllFlips ? Mathf.FloorToInt(TimeRemaining) : 0;
            int timeBonus = bonusSeconds * timeBonusPerSecond;
            int preBonusTotal = TotalScore;
            if (completedAllFlips)
            {
                TotalScore += timeBonus;
            }

            bool hasNext = !level1OnlyMode && completedAllFlips && (CurrentLevelIndex + 1 < Levels.Length);
            bool allCleared = !level1OnlyMode && completedAllFlips && (CurrentLevelIndex + 1 >= Levels.Length);

            string nextInfo;
            string ctaLabel;
            if (allCleared)
            {
                nextInfo = "CHAMPION! ALL 5 LEVELS CONQUERED  •  PRESS SPACE TO PLAY AGAIN";
                ctaLabel = "PLAY AGAIN  [ SPACE ]";
            }
            else if (hasNext)
            {
                LevelConfig nextCfg = Levels[CurrentLevelIndex + 1];
                nextInfo = $"NEXT: LEVEL {nextCfg.levelNumber}   |   {nextCfg.flipsNeeded} FLIPS   •   {Mathf.RoundToInt(nextCfg.duration)} SEC   •   {nextCfg.hint}";
                ctaLabel = $"LEVEL {nextCfg.levelNumber}  [ SPACE ]";
            }
            else if (!completedAllFlips)
            {
                nextInfo = $"RETRY LEVEL {cfg.levelNumber}   |   {cfg.flipsNeeded} FLIPS   •   {Mathf.RoundToInt(cfg.duration)} SEC   •   {cfg.hint}";
                ctaLabel = "RETRY LEVEL  [ SPACE ]";
            }
            else
            {
                LevelConfig nextCfg = Levels[1];
                nextInfo = $"NEXT: LEVEL {nextCfg.levelNumber}   |   {nextCfg.flipsNeeded} FLIPS   •   {Mathf.RoundToInt(nextCfg.duration)} SEC   •   {nextCfg.hint}";
                ctaLabel = "PLAY AGAIN  [ SPACE ]";
            }

            if (gameplayHudRoot != null) gameplayHudRoot.SetActive(false);
            if (target != null) target.SetActiveTarget(false);

            if (levelCompleteUI != null)
            {
                levelCompleteUI.Show(
                    cfg.levelNumber,
                    Levels.Length,
                    FlipsDone,
                    cfg.flipsNeeded,
                    preBonusTotal,
                    timeBonus,
                    bonusSeconds,
                    completedAllFlips,
                    allCleared,
                    nextInfo,
                    ctaLabel
                );
            }

            if (completedAllFlips && juice != null)
            {
                juice.PlayLevelWinCelebration();
            }
            if (sfx != null) sfx.PlayComplete(completedAllFlips);

            onLevelComplete?.Invoke(completedAllFlips);
        }

        private IEnumerator PulseRect(RectTransform rt, float peakScale, float duration)
        {
            if (rt == null) yield break;
            float t = 0f;
            while (t < duration)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / duration);
                float scale = Mathf.Lerp(1f, peakScale, Mathf.Sin(u * Mathf.PI));
                rt.localScale = Vector3.one * scale;
                yield return null;
            }
            rt.localScale = Vector3.one;
        }
    }
}
