using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using FlipStrike;

public static class FlipStrikeBuilder
{
    private const string ArtDir = "Assets/Art";
    private const string FontDir = "Assets/Fonts";
    private const string MatDir = "Assets/Materials";
    private const string PrefabDir = "Assets/Prefabs";
    private const string SceneDir = "Assets/Scenes";
    private const string ScenePath = SceneDir + "/FlipStrikeLevel1.unity";
    private const string WebGLOutDir = "Builds/WebGL";

    [MenuItem("FlipStrike/1. Build Complete Scene & Assets")]
    public static void BuildProject()
    {
        EnsureFolder(ArtDir);
        EnsureFolder(FontDir);
        EnsureFolder(MatDir);
        EnsureFolder(PrefabDir);
        EnsureFolder(SceneDir);

        ConfigureProjectSettings();
        EnsureEssentialShadersIncluded();
        GenerateAllSprites();
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        ConfigureSpriteImporters();
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        // Build/load Google Font TMP assets (SIL OFL)
        TMP_FontAsset fontDisplay = GetOrCreateTmpFont("RussoOne-Regular", "RussoOne_SDF");
        TMP_FontAsset fontLabel = GetOrCreateTmpFont("BarlowCondensed-ExtraBold", "BarlowExtraBold_SDF");
        TMP_FontAsset fontBody = GetOrCreateTmpFont("BarlowCondensed-Bold", "BarlowBold_SDF");
        TMP_FontAsset fallbackFont = FindFallbackTmpFont();
        if (fontDisplay == null) fontDisplay = fallbackFont;
        if (fontLabel == null) fontLabel = fontDisplay;
        if (fontBody == null) fontBody = fontLabel;

        // Load generated sprites
        Sprite spBullseye = LoadSprite("Target_Bullseye.png");
        Sprite spSheen = LoadSprite("Target_SheenRing.png");
        Sprite spRipple = LoadSprite("FX_RippleRing.png");
        Sprite spDroplet = LoadSprite("FX_Droplet.png");
        Sprite spCircle = LoadSprite("UI_Circle.png");
        Sprite spCircleOutline = LoadSprite("UI_CircleOutline.png");
        Sprite spCard = LoadSprite("UI_RoundedCard.png");
        Sprite spBottle = LoadSprite("UI_BottleIcon.png");
        Sprite spCheck = LoadSprite("UI_CheckIcon.png");
        Sprite spLock = LoadSprite("UI_LockIcon.png");
        Sprite spGlow = LoadSprite("UI_GlowHalo.png");
        Sprite spStar = LoadSprite("UI_StarEmblem.png");
        Sprite spTrophy = LoadSprite("UI_TrophyCup.png");
        Sprite spSunburst = LoadSprite("UI_SunburstRays.png");
        Sprite spSportyPanel = LoadSprite("UI_SportyPanelDark.png");
        Sprite spSportyStat = LoadSprite("UI_SportyStatDark.png");
        Sprite spSportyBanner = LoadSprite("UI_SportyBannerOrange.png");
        Sprite spSportyHud = LoadSprite("UI_SportyHudPlate.png");
        Sprite spButtonGreen = LoadSprite("UI_ButtonSportyGreen.png");
        Sprite spPlayTri = LoadSprite("UI_PlayTriangle.png");

        // Water material
        Shader waterShader = Shader.Find("FlipStrike/SportyWater");
        Material waterMat = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/Mat_SportyWater.mat");
        if (waterMat == null)
        {
            waterMat = new Material(waterShader) { name = "Mat_SportyWater" };
            AssetDatabase.CreateAsset(waterMat, MatDir + "/Mat_SportyWater.mat");
        }
        else
        {
            waterMat.shader = waterShader;
            EditorUtility.SetDirty(waterMat);
        }

        // Build reusable prefabs
        CreateRipplePrefab(spRipple);
        CreateDropletPrefab(spDroplet);
        CreatePopupPrefab(fontDisplay);
        CreateFlipSlotPrefab(spCircle, spCircleOutline, spBottle);

        // Create fresh scene
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // Reload prefab references cleanly after scene switch
        Image ripplePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDir + "/RippleFX.prefab").GetComponent<Image>();
        Image dropletPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDir + "/DropletFX.prefab").GetComponent<Image>();
        TMP_Text popupPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDir + "/PopupFX.prefab").GetComponent<TMP_Text>();
        GameObject flipSlotPrefabObj = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDir + "/FlipSlot.prefab");

        // Camera
        GameObject camObj = new GameObject("Main Camera");
        camObj.tag = "MainCamera";
        Camera cam = camObj.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.02f, 0.20f, 0.42f, 1f);
        cam.orthographic = true;
        cam.orthographicSize = 5f;
        camObj.transform.position = new Vector3(0f, 0f, -10f);
        camObj.AddComponent<AudioListener>();

        // EventSystem
        GameObject esObj = new GameObject("EventSystem");
        esObj.AddComponent<EventSystem>();
        esObj.AddComponent<StandaloneInputModule>();

        // Palette
        Color panelDark = new Color(0.03f, 0.11f, 0.24f, 0.94f);
        Color innerCardDark = new Color(0.02f, 0.08f, 0.18f, 0.96f);
        Color accentCyan = new Color(0.20f, 0.86f, 1f, 1f);
        Color accentGold = new Color(1f, 0.84f, 0.22f, 1f);
        Color accentOrange = new Color(1f, 0.38f, 0.10f, 1f);
        Color accentGreen = new Color(0.14f, 0.84f, 0.46f, 1f);
        Color softIce = new Color(0.76f, 0.90f, 1f, 0.88f);

        // Root Canvas (1920x1080 tabletop)
        GameObject canvasObj = new GameObject("FlipStrikeCanvas");
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
        canvasObj.AddComponent<GraphicRaycaster>();
        RectTransform canvasRT = canvasObj.GetComponent<RectTransform>();

        // 1. Animated Water Background
        GameObject waterObj = CreateUIObject("WaterBackground", canvasRT);
        StretchFull(waterObj.GetComponent<RectTransform>());
        RawImage waterImg = waterObj.AddComponent<RawImage>();
        waterImg.material = waterMat;
        waterImg.color = Color.white;
        waterImg.raycastTarget = false;
        WaterController waterCtrl = waterObj.AddComponent<WaterController>();

        // 2. Playfield Shake Container
        GameObject shakeObj = CreateUIObject("PlayfieldShakeContainer", canvasRT);
        RectTransform shakeRT = shakeObj.GetComponent<RectTransform>();
        StretchFull(shakeRT);

        // Full-screen click catcher
        GameObject inputObj = CreateUIObject("ClickInputCatcher", shakeRT);
        StretchFull(inputObj.GetComponent<RectTransform>());
        Image inputImg = inputObj.AddComponent<Image>();
        inputImg.color = new Color(0f, 0f, 0f, 0f);
        inputImg.raycastTarget = true;
        FlipInputHandler inputHandler = inputObj.AddComponent<FlipInputHandler>();

        // Moving Bullseye Target (Level 1 = Large: 310x310)
        GameObject targetObj = CreateUIObject("MovingTarget", shakeRT);
        RectTransform targetRT = targetObj.GetComponent<RectTransform>();
        SetAnchored(targetRT, Vector2.zero, new Vector2(310f, 310f));

        GameObject shadowObj = CreateUIObject("TargetShadow", targetRT);
        SetAnchored(shadowObj.GetComponent<RectTransform>(), new Vector2(0f, -14f), new Vector2(336f, 336f));
        Image shadowImg = shadowObj.AddComponent<Image>();
        shadowImg.sprite = spCircle;
        shadowImg.color = new Color(0.01f, 0.08f, 0.20f, 0.48f);
        shadowImg.raycastTarget = false;

        GameObject flashRingObj = CreateUIObject("ImpactFlashRing", targetRT);
        SetAnchored(flashRingObj.GetComponent<RectTransform>(), Vector2.zero, new Vector2(322f, 322f));
        Image flashRingImg = flashRingObj.AddComponent<Image>();
        flashRingImg.sprite = spRipple;
        flashRingImg.color = new Color(1f, 0.90f, 0.35f, 0f);
        flashRingImg.raycastTarget = false;

        GameObject bullseyeObj = CreateUIObject("BullseyeSprite", targetRT);
        StretchFull(bullseyeObj.GetComponent<RectTransform>());
        Image bullseyeImg = bullseyeObj.AddComponent<Image>();
        bullseyeImg.sprite = spBullseye;
        bullseyeImg.preserveAspect = true;
        bullseyeImg.raycastTarget = false;

        GameObject sheenObj = CreateUIObject("SheenRing", targetRT);
        SetAnchored(sheenObj.GetComponent<RectTransform>(), Vector2.zero, new Vector2(318f, 318f));
        Image sheenImg = sheenObj.AddComponent<Image>();
        sheenImg.sprite = spSheen;
        sheenImg.color = new Color(1f, 1f, 1f, 0.68f);
        sheenImg.raycastTarget = false;

        TargetDrift targetDrift = targetObj.AddComponent<TargetDrift>();
        SetRef(targetDrift, "sheenRing", sheenRT_get(sheenObj));
        SetRef(targetDrift, "impactFlashRing", flashRingImg);
        SetRef(targetDrift, "water", waterCtrl);

        // Effects Layer
        GameObject fxObj = CreateUIObject("EffectsLayer", shakeRT);
        RectTransform fxRT = fxObj.GetComponent<RectTransform>();
        StretchFull(fxRT);

        // 3. Screen 1 Gameplay HUD (STRICTLY 5 elements, sporty corners, wide-open center!)
        GameObject hudObj = CreateUIObject("GameplayHUD", canvasRT);
        RectTransform hudRT = hudObj.GetComponent<RectTransform>();
        StretchFull(hudRT);

        // TOP-LEFT: LEVEL 1 / 5 (Unified Sporty Broadcast Plate)
        GameObject levelBadge = CreateSportyBadge("LevelBadge", hudRT, spSportyHud, Color.white, accentCyan,
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(44f, -38f), new Vector2(326f, 98f));
        TMP_Text levelLabel = CreateText("LevelLabel", levelBadge.transform, fontLabel, "CURRENT LEVEL", 19, FontStyles.Normal, accentCyan, TextAlignmentOptions.Center, 2.4f);
        PlaceBand(levelLabel.rectTransform, 0.62f, 0.90f);
        TMP_Text levelText = CreateText("LevelText", levelBadge.transform, fontDisplay, "LEVEL 1 / 5", 38, FontStyles.Normal, Color.white, TextAlignmentOptions.Center, 1.0f);
        PlaceBand(levelText.rectTransform, 0.08f, 0.66f);

        // TOP-RIGHT: 30s Timer
        GameObject timerBadge = CreateSportyBadge("TimerBadge", hudRT, spSportyHud, Color.white, Color.white,
            new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
            new Vector2(-44f, -38f), new Vector2(216f, 130f));
        Image timerBadgeImg = timerBadge.GetComponent<Image>();
        Image timerAccentBarImg = timerBadge.transform.Find("TopAccentBar").GetComponent<Image>();
        TMP_Text timerLabel = CreateText("TimerLabel", timerBadge.transform, fontLabel, "TIME LEFT", 20, FontStyles.Normal, softIce, TextAlignmentOptions.Center, 2.4f);
        PlaceBand(timerLabel.rectTransform, 0.70f, 0.92f);
        TMP_Text timerText = CreateText("TimerText", timerBadge.transform, fontDisplay, "30", 74, FontStyles.Normal, Color.white, TextAlignmentOptions.Center, 1.2f);
        PlaceBand(timerText.rectTransform, 0.06f, 0.72f);

        // BOTTOM-LEFT: Flip Slots (2 upright bottle icons + 0 / 2)
        GameObject flipsBadge = CreateSportyBadge("FlipsBadge", hudRT, spSportyHud, Color.white, accentGreen,
            new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f),
            new Vector2(44f, 38f), new Vector2(436f, 136f));

        FlipSlotUI slot0 = ((GameObject)PrefabUtility.InstantiatePrefab(flipSlotPrefabObj, flipsBadge.transform)).GetComponent<FlipSlotUI>();
        slot0.name = "FlipSlot_1";
        RectTransform s0rt = slot0.GetComponent<RectTransform>();
        s0rt.anchorMin = new Vector2(0f, 0.5f);
        s0rt.anchorMax = new Vector2(0f, 0.5f);
        s0rt.pivot = new Vector2(0.5f, 0.5f);
        s0rt.sizeDelta = new Vector2(92f, 92f);
        s0rt.anchoredPosition = new Vector2(68f, -4f);

        FlipSlotUI slot1 = ((GameObject)PrefabUtility.InstantiatePrefab(flipSlotPrefabObj, flipsBadge.transform)).GetComponent<FlipSlotUI>();
        slot1.name = "FlipSlot_2";
        RectTransform s1rt = slot1.GetComponent<RectTransform>();
        s1rt.anchorMin = new Vector2(0f, 0.5f);
        s1rt.anchorMax = new Vector2(0f, 0.5f);
        s1rt.pivot = new Vector2(0.5f, 0.5f);
        s1rt.sizeDelta = new Vector2(92f, 92f);
        s1rt.anchoredPosition = new Vector2(178f, -4f);

        TMP_Text flipsLabel = CreateText("FlipsLabel", flipsBadge.transform, fontLabel, "FLIPS", 20, FontStyles.Normal, accentGreen, TextAlignmentOptions.Center, 2.5f);
        flipsLabel.rectTransform.anchorMin = new Vector2(0.56f, 0.68f);
        flipsLabel.rectTransform.anchorMax = new Vector2(0.95f, 0.90f);
        flipsLabel.rectTransform.offsetMin = Vector2.zero;
        flipsLabel.rectTransform.offsetMax = Vector2.zero;

        TMP_Text flipCountText = CreateText("FlipCountText", flipsBadge.transform, fontDisplay, "0 / 2", 52, FontStyles.Normal, Color.white, TextAlignmentOptions.Center, 1.0f);
        flipCountText.rectTransform.anchorMin = new Vector2(0.55f, 0.08f);
        flipCountText.rectTransform.anchorMax = new Vector2(0.96f, 0.68f);
        flipCountText.rectTransform.offsetMin = Vector2.zero;
        flipCountText.rectTransform.offsetMax = Vector2.zero;

        // BOTTOM-RIGHT: Score
        GameObject scoreBadge = CreateSportyBadge("ScoreBadge", hudRT, spSportyHud, Color.white, accentGold,
            new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f),
            new Vector2(-44f, 38f), new Vector2(296f, 136f));
        TMP_Text scoreLabel = CreateText("ScoreLabel", scoreBadge.transform, fontLabel, "SCORE", 20, FontStyles.Normal, accentGold, TextAlignmentOptions.Center, 2.6f);
        PlaceBand(scoreLabel.rectTransform, 0.70f, 0.91f);
        TMP_Text scoreText = CreateText("ScoreText", scoreBadge.transform, fontDisplay, "0", 72, FontStyles.Normal, accentGold, TextAlignmentOptions.Center, 1.2f);
        PlaceBand(scoreText.rectTransform, 0.06f, 0.70f);

        // 4. Screen 2: UNIFIED SPORTY COMPETITIVE BROADCAST LEVEL COMPLETE SCREEN
        // Matches Screen 1's carbon-navy chamfered plates 100% — bright, energetic, competitive, never childish!
        GameObject completeRoot = CreateUIObject("LevelCompleteOverlay", canvasRT);
        StretchFull(completeRoot.GetComponent<RectTransform>());
        Image dimBg = completeRoot.AddComponent<Image>();
        dimBg.color = new Color(0.01f, 0.06f, 0.16f, 0.78f);
        dimBg.raycastTarget = true;

        // Soft glowing stadium radial aura behind panel
        GameObject backHaloObj = CreateUIObject("BackStadiumHalo", completeRoot.transform);
        SetAnchored(backHaloObj.GetComponent<RectTransform>(), new Vector2(0f, 10f), new Vector2(1500f, 1020f));
        Image backHaloImg = backHaloObj.AddComponent<Image>();
        backHaloImg.sprite = spGlow;
        backHaloImg.color = new Color(0.16f, 0.74f, 1f, 0.20f);
        backHaloImg.raycastTarget = false;

        // Centered Sporty Carbon-Navy Chamfered Broadcast Panel
        GameObject cardObj = CreateUIObject("CompleteCard", completeRoot.transform);
        RectTransform cardRT = cardObj.GetComponent<RectTransform>();
        SetAnchored(cardRT, new Vector2(0f, -34f), new Vector2(1260f, 758f));

        GameObject cardShadow = CreateUIObject("CardShadow", cardRT);
        SetAnchored(cardShadow.GetComponent<RectTransform>(), new Vector2(0f, -14f), new Vector2(1278f, 774f));
        Image csImg = cardShadow.AddComponent<Image>();
        csImg.sprite = spCard;
        csImg.type = Image.Type.Sliced;
        csImg.color = new Color(0f, 0f, 0f, 0.45f);
        csImg.raycastTarget = false;

        GameObject cardBgObj = CreateUIObject("SportyPanelBg", cardRT);
        StretchFull(cardBgObj.GetComponent<RectTransform>());
        Image cardBgImg = cardBgObj.AddComponent<Image>();
        cardBgImg.sprite = spSportyPanel;
        cardBgImg.preserveAspect = false;
        cardBgImg.raycastTarget = false;

        // Sharp Gold Top Accent Bar on Panel
        AddTopAccentBar(cardRT, accentGold, 440f);

        // Rotating Golden Stadium Rays behind metallic Trophy
        GameObject sunburstObj = CreateUIObject("SunburstRays", cardRT);
        RectTransform sunburstRT = sunburstObj.GetComponent<RectTransform>();
        SetAnchored(sunburstRT, new Vector2(0f, 386f), new Vector2(460f, 460f));
        Image sunburstImg = sunburstObj.AddComponent<Image>();
        sunburstImg.sprite = spSunburst;
        sunburstImg.color = new Color(1f, 0.86f, 0.28f, 0.78f);
        sunburstImg.raycastTarget = false;

        // Sleek Metallic 3D Golden Champion Trophy Cup bursting above top edge
        GameObject trophyObj = CreateUIObject("TrophyCup", cardRT);
        RectTransform trophyRT = trophyObj.GetComponent<RectTransform>();
        SetAnchored(trophyRT, new Vector2(0f, 390f), new Vector2(226f, 226f));
        Image trophyImg = trophyObj.AddComponent<Image>();
        trophyImg.sprite = spTrophy;
        trophyImg.preserveAspect = true;
        trophyImg.raycastTarget = false;

        // Slanted Electric-Orange Broadcast Header Banner: LEVEL COMPLETE!
        GameObject bannerObj = CreateUIObject("SportyHeaderBanner", cardRT);
        SetAnchored(bannerObj.GetComponent<RectTransform>(), new Vector2(0f, 250f), new Vector2(680f, 102f));
        Image headerBannerImg = bannerObj.AddComponent<Image>();
        headerBannerImg.sprite = spSportyBanner;
        headerBannerImg.preserveAspect = false;
        headerBannerImg.raycastTarget = false;

        TMP_Text titleText = CreateText("TitleText", bannerObj.transform, fontDisplay, "LEVEL COMPLETE!", 54, FontStyles.Normal, Color.white, TextAlignmentOptions.Center, 2.2f);
        SetAnchored(titleText.rectTransform, new Vector2(0f, 4f), new Vector2(600f, 76f));
        ApplyTextOutline(titleText, new Color(0.24f, 0.06f, 0.01f, 0.90f), 0.14f);

        // Crisp Athletic Status Strip ("GREAT STRIKE — TARGET CONQUERED" / "TIME UP — ROUND FINISHED")
        GameObject statusPill = CreateCard("StatusStrip", cardRT, spCard, new Color(0.10f, 0.82f, 0.42f, 0.22f),
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0f, 174f), new Vector2(560f, 42f));
        Image statusPillImg = statusPill.GetComponent<Image>();
        TMP_Text statusText = CreateText("StatusText", statusPill.transform, fontLabel, "GREAT STRIKE — TARGET CONQUERED", 25, FontStyles.Normal, new Color(0.32f, 1f, 0.64f, 1f), TextAlignmentOptions.Center, 2.4f);
        StretchFull(statusText.rectTransform);

        // LEFT STAT PLATE: CONSISTENT BOTTLE FLIP SLOTS + "2 / 2"
        GameObject leftStat = CreateUIObject("FlipsStatPlate", cardRT);
        SetAnchored(leftStat.GetComponent<RectTransform>(), new Vector2(-296f, 52f), new Vector2(512f, 166f));
        Image lsImg = leftStat.AddComponent<Image>();
        lsImg.sprite = spSportyStat;
        lsImg.preserveAspect = false;
        lsImg.raycastTarget = false;
        AddTopAccentBar(leftStat.GetComponent<RectTransform>(), accentGreen, 280f);

        TMP_Text flipsLbl = CreateText("FlipsLabel", leftStat.transform, fontLabel, "FLIPS ACHIEVED", 22, FontStyles.Normal, accentGreen, TextAlignmentOptions.Center, 2.8f);
        SetAnchored(flipsLbl.rectTransform, new Vector2(0f, 52f), new Vector2(440f, 28f));

        FlipSlotUI rSlot0 = ((GameObject)PrefabUtility.InstantiatePrefab(flipSlotPrefabObj, leftStat.transform)).GetComponent<FlipSlotUI>();
        rSlot0.name = "ResultSlot_1";
        SetAnchored(rSlot0.GetComponent<RectTransform>(), new Vector2(-148f, -14f), new Vector2(88f, 88f));

        FlipSlotUI rSlot1 = ((GameObject)PrefabUtility.InstantiatePrefab(flipSlotPrefabObj, leftStat.transform)).GetComponent<FlipSlotUI>();
        rSlot1.name = "ResultSlot_2";
        SetAnchored(rSlot1.GetComponent<RectTransform>(), new Vector2(-46f, -14f), new Vector2(88f, 88f));

        TMP_Text flipsResultText = CreateText("FlipsResultText", leftStat.transform, fontDisplay, "2 / 2", 68, FontStyles.Normal, Color.white, TextAlignmentOptions.Center, 1.0f);
        SetAnchored(flipsResultText.rectTransform, new Vector2(122f, -14f), new Vector2(210f, 84f));

        // RIGHT STAT PLATE: SCORE BREAKDOWN
        GameObject scoreSum = CreateUIObject("ScoreStatPlate", cardRT);
        SetAnchored(scoreSum.GetComponent<RectTransform>(), new Vector2(272f, 52f), new Vector2(560f, 166f));
        Image ssImg = scoreSum.AddComponent<Image>();
        ssImg.sprite = spSportyStat;
        ssImg.preserveAspect = false;
        ssImg.raycastTarget = false;
        AddTopAccentBar(scoreSum.GetComponent<RectTransform>(), accentGold, 300f);

        TMP_Text baseLbl = CreateText("BaseScoreLabel", scoreSum.transform, fontLabel, "FLIP SCORE", 23, FontStyles.Normal, softIce, TextAlignmentOptions.Left, 1.8f);
        SetAnchored(baseLbl.rectTransform, new Vector2(-108f, 46f), new Vector2(280f, 28f));
        TMP_Text baseScoreText = CreateText("BaseScoreText", scoreSum.transform, fontDisplay, "200", 30, FontStyles.Normal, Color.white, TextAlignmentOptions.Right, 0.8f);
        SetAnchored(baseScoreText.rectTransform, new Vector2(158f, 46f), new Vector2(170f, 32f));

        TMP_Text bonusLbl = CreateText("TimeBonusLabel", scoreSum.transform, fontLabel, "TIME BONUS  (0s × 10)", 23, FontStyles.Normal, accentGreen, TextAlignmentOptions.Left, 1.6f);
        SetAnchored(bonusLbl.rectTransform, new Vector2(-98f, 8f), new Vector2(300f, 28f));
        TMP_Text timeBonusText = CreateText("TimeBonusText", scoreSum.transform, fontDisplay, "+0", 30, FontStyles.Normal, accentGreen, TextAlignmentOptions.Right, 0.8f);
        SetAnchored(timeBonusText.rectTransform, new Vector2(158f, 8f), new Vector2(170f, 32f));

        GameObject div = CreateUIObject("Divider", scoreSum.transform);
        SetAnchored(div.GetComponent<RectTransform>(), new Vector2(0f, -15f), new Vector2(492f, 2f));
        div.AddComponent<Image>().color = new Color(0.45f, 0.82f, 1f, 0.25f);

        TMP_Text totalLbl = CreateText("TotalLabel", scoreSum.transform, fontLabel, "TOTAL SCORE", 27, FontStyles.Normal, accentGold, TextAlignmentOptions.Left, 2.2f);
        SetAnchored(totalLbl.rectTransform, new Vector2(-108f, -47f), new Vector2(280f, 36f));
        TMP_Text totalScoreText = CreateText("TotalScoreText", scoreSum.transform, fontDisplay, "200", 52, FontStyles.Normal, accentGold, TextAlignmentOptions.Right, 1.0f);
        SetAnchored(totalScoreText.rectTransform, new Vector2(146f, -47f), new Vector2(200f, 52f));

        // LEVELS 1–5 ESPORTS ROADMAP
        GameObject pathObj = CreateUIObject("LevelProgressPath", cardRT);
        SetAnchored(pathObj.GetComponent<RectTransform>(), new Vector2(0f, -96f), new Vector2(1020f, 134f));

        TMP_Text pathTitle = CreateText("PathTitle", pathObj.transform, fontLabel, "COMPETITION PATH  •  LEVELS 1 – 5", 20, FontStyles.Normal, softIce, TextAlignmentOptions.Center, 3.0f);
        SetAnchored(pathTitle.rectTransform, new Vector2(0f, 54f), new Vector2(680f, 26f));

        GameObject trackBg = CreateUIObject("TrackBg", pathObj.transform);
        SetAnchored(trackBg.GetComponent<RectTransform>(), new Vector2(0f, 4f), new Vector2(800f, 12f));
        Image trackBgImg = trackBg.AddComponent<Image>();
        trackBgImg.sprite = spCard;
        trackBgImg.type = Image.Type.Sliced;
        trackBgImg.color = new Color(0.35f, 0.58f, 0.78f, 0.30f);

        GameObject trackFill = CreateUIObject("TrackFill", trackBg.transform);
        StretchFull(trackFill.GetComponent<RectTransform>());
        Image trackFillImg = trackFill.AddComponent<Image>();
        trackFillImg.sprite = spCircle;
        trackFillImg.color = accentGreen;
        trackFillImg.type = Image.Type.Filled;
        trackFillImg.fillMethod = Image.FillMethod.Horizontal;
        trackFillImg.fillOrigin = 0;
        trackFillImg.fillAmount = 0f;

        Image[] nodeImages = new Image[5];
        Image nextNodeGlow = null;
        string[] nodeLabels = { "L1 • DONE", "L2 • NEXT", "L3 • LOCKED", "L4 • LOCKED", "L5 • LOCKED" };

        for (int i = 0; i < 5; i++)
        {
            float x = -400f + i * 200f;
            if (i == 1)
            {
                GameObject nGlow = CreateUIObject("NextNodeGlow", pathObj.transform);
                SetAnchored(nGlow.GetComponent<RectTransform>(), new Vector2(x, 4f), new Vector2(118f, 118f));
                nextNodeGlow = nGlow.AddComponent<Image>();
                nextNodeGlow.sprite = spGlow;
                nextNodeGlow.color = new Color(1f, 0.42f, 0.12f, 0.48f);
                nextNodeGlow.raycastTarget = false;
            }

            GameObject nodeObj = CreateUIObject($"Node_L{i + 1}", pathObj.transform);
            SetAnchored(nodeObj.GetComponent<RectTransform>(), new Vector2(x, 4f), new Vector2(76f, 76f));
            Image nodeBg = nodeObj.AddComponent<Image>();
            nodeBg.sprite = spCircle;
            nodeBg.color = i == 0 ? accentGreen : (i == 1 ? accentOrange : new Color(0.20f, 0.30f, 0.44f, 0.95f));
            nodeImages[i] = nodeBg;

            GameObject ring = CreateUIObject("Ring", nodeObj.transform);
            SetAnchored(ring.GetComponent<RectTransform>(), Vector2.zero, new Vector2(84f, 84f));
            Image ringImg = ring.AddComponent<Image>();
            ringImg.sprite = spCircleOutline;
            ringImg.color = new Color(1f, 1f, 1f, i <= 1 ? 0.92f : 0.28f);

            if (i == 0)
            {
                GameObject icon = CreateUIObject("Icon", nodeObj.transform);
                SetAnchored(icon.GetComponent<RectTransform>(), Vector2.zero, new Vector2(42f, 42f));
                Image ic = icon.AddComponent<Image>();
                ic.sprite = spCheck;
                ic.color = Color.white;
            }
            else if (i == 1)
            {
                TMP_Text num = CreateText("Num", nodeObj.transform, fontDisplay, "2", 40, FontStyles.Normal, Color.white, TextAlignmentOptions.Center, 0f);
                StretchFull(num.rectTransform);
            }
            else
            {
                GameObject icon = CreateUIObject("Icon", nodeObj.transform);
                SetAnchored(icon.GetComponent<RectTransform>(), Vector2.zero, new Vector2(32f, 32f));
                Image ic = icon.AddComponent<Image>();
                ic.sprite = spLock;
                ic.color = new Color(0.75f, 0.86f, 0.96f, 0.65f);
            }

            TMP_Text lbl = CreateText($"Lbl_{i + 1}", pathObj.transform, fontLabel, nodeLabels[i], 20, FontStyles.Normal,
                i == 0 ? accentGreen : (i == 1 ? accentOrange : new Color(0.65f, 0.76f, 0.88f, 0.60f)),
                TextAlignmentOptions.Center, 1.8f);
            SetAnchored(lbl.rectTransform, new Vector2(x, -54f), new Vector2(170f, 26f));
        }

        // Next Level Broadcast Bar
        GameObject nextBar = CreateUIObject("NextLevelBar", cardRT);
        SetAnchored(nextBar.GetComponent<RectTransform>(), new Vector2(0f, -196f), new Vector2(1070f, 54f));
        Image nbBg = nextBar.AddComponent<Image>();
        nbBg.sprite = spCard;
        nbBg.type = Image.Type.Sliced;
        nbBg.color = new Color(1f, 0.36f, 0.08f, 0.16f);
        GameObject nbLine = CreateUIObject("LeftBar", nextBar.transform);
        RectTransform nlrt = nbLine.GetComponent<RectTransform>();
        nlrt.anchorMin = new Vector2(0f, 0f);
        nlrt.anchorMax = new Vector2(0f, 1f);
        nlrt.pivot = new Vector2(0f, 0.5f);
        nlrt.sizeDelta = new Vector2(8f, 0f);
        nlrt.anchoredPosition = Vector2.zero;
        nbLine.AddComponent<Image>().color = accentOrange;

        TMP_Text nextInfoText = CreateText("NextLevelInfoText", nextBar.transform, fontLabel,
            "NEXT: LEVEL 2   |   3 FLIPS   •   30 SEC   •   FASTER & SMALLER TARGET",
            26, FontStyles.Normal, new Color(1f, 0.92f, 0.76f, 1f), TextAlignmentOptions.Center, 1.8f);
        StretchFull(nextInfoText.rectTransform);

        // Single-pass "GET READY! -> 3 -> 2 -> 1" cue
        TMP_Text getReadyText = CreateText("GetReadyText", cardRT, fontDisplay, "GET READY!", 56, FontStyles.Normal, accentGold, TextAlignmentOptions.Center, 2.2f);
        SetAnchored(getReadyText.rectTransform, new Vector2(0f, -296f), new Vector2(680f, 82f));
        ApplyTextOutline(getReadyText, new Color(0.02f, 0.08f, 0.20f, 0.95f), 0.18f);

        // Sleek Chamfered 3D Emerald Sporty CTA Button ("▶ PLAY AGAIN  [ SPACE ]")
        GameObject playAgainObj = CreateUIObject("PlayAgainButton", cardRT);
        SetAnchored(playAgainObj.GetComponent<RectTransform>(), new Vector2(0f, -298f), new Vector2(540f, 104f));
        Image paImg = playAgainObj.AddComponent<Image>();
        paImg.sprite = spButtonGreen;
        paImg.preserveAspect = false;
        paImg.raycastTarget = true;
        Button paBtn = playAgainObj.AddComponent<Button>();
        paBtn.targetGraphic = paImg;
        ColorBlock cb = paBtn.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = new Color(1f, 1f, 1f, 0.94f);
        cb.pressedColor = new Color(0.86f, 0.96f, 0.88f, 1f);
        paBtn.colors = cb;

        GameObject playIconObj = CreateUIObject("PlayIcon", playAgainObj.transform);
        SetAnchored(playIconObj.GetComponent<RectTransform>(), new Vector2(-194f, 4f), new Vector2(34f, 34f));
        Image pIc = playIconObj.AddComponent<Image>();
        pIc.sprite = spPlayTri;
        pIc.color = Color.white;
        pIc.raycastTarget = false;

        TMP_Text paText = CreateText("Label", playAgainObj.transform, fontDisplay, "PLAY AGAIN  [ SPACE ]", 34, FontStyles.Normal, Color.white, TextAlignmentOptions.Center, 1.4f);
        SetAnchored(paText.rectTransform, new Vector2(22f, 4f), new Vector2(420f, 62f));
        ApplyTextOutline(paText, new Color(0.03f, 0.34f, 0.16f, 0.90f), 0.14f);
        playAgainObj.SetActive(false);

        completeRoot.SetActive(false);

        // 5. GameManager object tying all systems together
        GameObject gmObj = new GameObject("GameManager");
        ProceduralAudio sfx = gmObj.AddComponent<ProceduralAudio>();
        FeedbackJuice juice = gmObj.AddComponent<FeedbackJuice>();
        LevelCompleteUI lcUI = gmObj.AddComponent<LevelCompleteUI>();
        FlipStrikeManager manager = gmObj.AddComponent<FlipStrikeManager>();

        // Wire WaterController
        SetRef(waterCtrl, "waterRawImage", waterImg);
        SetRef(waterCtrl, "playfieldRect", canvasRT);

        // Wire FlipInputHandler
        SetRef(inputHandler, "gameManager", manager);
        SetRef(inputHandler, "target", targetDrift);
        SetRef(inputHandler, "playfieldRect", canvasRT);

        // Wire FeedbackJuice
        SetRef(juice, "effectsLayer", fxRT);
        SetRef(juice, "shakeContainer", shakeRT);
        SetRef(juice, "ripplePrefab", ripplePrefab);
        SetRef(juice, "dropletPrefab", dropletPrefab);
        SetRef(juice, "popupPrefab", popupPrefab);

        // Wire LevelCompleteUI
        SetRef(lcUI, "root", completeRoot);
        SetRef(lcUI, "cardTransform", cardRT);
        SetRef(lcUI, "trophyTransform", trophyRT);
        SetRef(lcUI, "sunburstTransform", sunburstRT);
        SetRef(lcUI, "headerBannerImg", headerBannerImg);
        SetRef(lcUI, "statusPillBg", statusPillImg);
        SetRef(lcUI, "statusText", statusText);
        SetRef(lcUI, "flipsResultText", flipsResultText);
        SetRef(lcUI, "baseScoreText", baseScoreText);
        SetRef(lcUI, "timeBonusLabelText", bonusLbl);
        SetRef(lcUI, "timeBonusText", timeBonusText);
        SetRef(lcUI, "totalScoreText", totalScoreText);
        SetRef(lcUI, "nextLevelInfoText", nextInfoText);
        SetRef(lcUI, "getReadyText", getReadyText);
        SetRef(lcUI, "playAgainButtonObj", playAgainObj);
        SetRef(lcUI, "playAgainButton", paBtn);
        SetRef(lcUI, "gameManager", manager);
        SetRef(lcUI, "progressFillBar", trackFillImg);
        SetRef(lcUI, "nextNodeGlow", nextNodeGlow);
        SetRef(lcUI, "sfx", sfx);
        SetArrayRef(lcUI, "resultFlipSlots", new Object[] { rSlot0, rSlot1 });
        SetArrayRef(lcUI, "levelNodes", nodeImages);

        // Wire FlipStrikeManager
        SetRef(manager, "gameplayHudRoot", hudObj);
        SetRef(manager, "levelText", levelText);
        SetRef(manager, "timerText", timerText);
        SetRef(manager, "scoreText", scoreText);
        SetRef(manager, "flipCountText", flipCountText);
        SetRef(manager, "timerBadge", timerBadge.GetComponent<RectTransform>());
        SetRef(manager, "timerBadgeBg", timerBadgeImg);
        SetRef(manager, "timerAccentBar", timerAccentBarImg);
        SetRef(manager, "scoreBadge", scoreBadge.GetComponent<RectTransform>());
        SetRef(manager, "target", targetDrift);
        SetRef(manager, "juice", juice);
        SetRef(manager, "water", waterCtrl);
        SetRef(manager, "sfx", sfx);
        SetRef(manager, "levelCompleteUI", lcUI);
        SetArrayRef(manager, "flipSlots", new Object[] { slot0, slot1 });

        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        AssetDatabase.SaveAssets();
        Debug.Log("[FlipStrikeBuilder] PRO UI + OFL Google Fonts built cleanly at " + ScenePath);
    }

    private static RectTransform sheenRT_get(GameObject o) => o.GetComponent<RectTransform>();

    [MenuItem("FlipStrike/2. Build WebGL (1920x1080)")]
    public static void BuildWebGL()
    {
        EnsureEssentialShadersIncluded();
        EnsureFolder("Builds");
        BuildPlayerOptions opts = new BuildPlayerOptions
        {
            scenes = new[] { ScenePath },
            locationPathName = WebGLOutDir,
            target = BuildTarget.WebGL,
            options = BuildOptions.None
        };

        var report = BuildPipeline.BuildPlayer(opts);
        Debug.Log($"[FlipStrikeBuilder] WebGL Build Result: {report.summary.result}, Size: {report.summary.totalSize} bytes, Errors: {report.summary.totalErrors}");
        if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
        {
            EditorApplication.Exit(1);
            return;
        }
        WriteResponsiveIndexHtml();
    }

    public static void EnsureEssentialShadersIncluded()
    {
        var graphicsAssets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset");
        if (graphicsAssets == null || graphicsAssets.Length == 0) return;

        SerializedObject so = new SerializedObject(graphicsAssets[0]);
        SerializedProperty list = so.FindProperty("m_AlwaysIncludedShaders");
        if (list == null) return;

        string[] requiredShaders =
        {
            "UI/Default",
            "UI/DefaultETC1",
            "Sprites/Default",
            "FlipStrike/SportyWater",
            "TextMeshPro/Distance Field",
            "TextMeshPro/Mobile/Distance Field"
        };

        bool changed = false;
        foreach (string shaderName in requiredShaders)
        {
            Shader s = Shader.Find(shaderName);
            if (s == null)
            {
                Debug.LogWarning("[FlipStrikeBuilder] Shader not found: " + shaderName);
                continue;
            }
            bool exists = false;
            for (int i = 0; i < list.arraySize; i++)
            {
                if (list.GetArrayElementAtIndex(i).objectReferenceValue == s)
                {
                    exists = true;
                    break;
                }
            }
            if (!exists)
            {
                int idx = list.arraySize;
                list.InsertArrayElementAtIndex(idx);
                list.GetArrayElementAtIndex(idx).objectReferenceValue = s;
                changed = true;
                Debug.Log("[FlipStrikeBuilder] Added shader to AlwaysIncludedShaders: " + shaderName);
            }
        }

        if (changed)
        {
            so.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
        }
    }

    private static void WriteResponsiveIndexHtml()
    {
        string htmlPath = Path.Combine(WebGLOutDir, "index.html");
        string html = @"<!DOCTYPE html>
<html lang=""en-us"">
  <head>
    <meta charset=""utf-8"">
    <meta name=""viewport"" content=""width=device-width, initial-scale=1.0"">
    <title>Flip Strike</title>
    <style>
      * { margin: 0; padding: 0; box-sizing: border-box; }
      html, body {
        width: 100%;
        height: 100%;
        overflow: hidden;
        background: #04152c;
        display: flex;
        align-items: center;
        justify-content: center;
        font-family: 'Segoe UI', Arial, sans-serif;
      }
      #unity-container {
        position: relative;
        width: 100%;
        height: 100%;
        display: flex;
        align-items: center;
        justify-content: center;
      }
      #unity-canvas {
        width: 100%;
        height: 100%;
        max-width: 177.7778vh;
        max-height: 56.25vw;
        display: block;
        background: #05264f;
      }
      #unity-loading-bar {
        position: absolute;
        inset: 0;
        display: flex;
        flex-direction: column;
        align-items: center;
        justify-content: center;
        background: linear-gradient(180deg, #062850 0%, #04162d 100%);
        color: #ffffff;
        z-index: 10;
      }
      #loading-title {
        font-size: clamp(22px, 4vw, 44px);
        font-weight: 800;
        letter-spacing: 3px;
        margin-bottom: 14px;
        color: #ffd42e;
      }
      #progress-wrap {
        width: min(320px, 60vw);
        height: 12px;
        border-radius: 999px;
        background: rgba(255,255,255,0.16);
        overflow: hidden;
      }
      #progress-fill {
        width: 0%;
        height: 100%;
        background: linear-gradient(90deg, #1ad66e, #2cd6ff);
        transition: width 0.1s linear;
      }
      #fs-btn {
        position: absolute;
        top: 8px;
        right: 8px;
        z-index: 5;
        background: rgba(5, 22, 46, 0.72);
        color: #fff;
        border: 1px solid rgba(44, 214, 255, 0.45);
        border-radius: 6px;
        padding: 4px 9px;
        font-size: 11px;
        font-weight: 700;
        cursor: pointer;
        opacity: 0.75;
      }
      #fs-btn:hover { opacity: 1; background: rgba(10, 42, 82, 0.92); }
    </style>
  </head>
  <body>
    <div id=""unity-container"">
      <canvas id=""unity-canvas"" width=""1920"" height=""1080"" tabindex=""-1""></canvas>
      <div id=""unity-loading-bar"">
        <div id=""loading-title"">FLIP STRIKE</div>
        <div id=""progress-wrap""><div id=""progress-fill""></div></div>
      </div>
      <button id=""fs-btn"" title=""Fullscreen"">FULLSCREEN</button>
    </div>
    <script>
      var canvas = document.querySelector('#unity-canvas');
      var loadingBar = document.querySelector('#unity-loading-bar');
      var progressFill = document.querySelector('#progress-fill');
      var fsBtn = document.querySelector('#fs-btn');

      var loaderUrl = 'Build/WebGL.loader.js';
      var config = {
        arguments: [],
        dataUrl: 'Build/WebGL.data',
        frameworkUrl: 'Build/WebGL.framework.js',
        codeUrl: 'Build/WebGL.wasm',
        streamingAssetsUrl: 'StreamingAssets',
        companyName: 'FlipStrike',
        productName: 'Flip Strike',
        productVersion: '1.0',
        devicePixelRatio: Math.min(window.devicePixelRatio || 1, 2)
      };

      var script = document.createElement('script');
      script.src = loaderUrl;
      script.onload = function() {
        createUnityInstance(canvas, config, function(progress) {
          progressFill.style.width = (100 * progress) + '%';
        }).then(function(unityInstance) {
          loadingBar.style.display = 'none';
          fsBtn.onclick = function() { unityInstance.SetFullscreen(1); };
        }).catch(function(message) {
          console.error(message);
        });
      };
      document.body.appendChild(script);
    </script>
  </body>
</html>";
        File.WriteAllText(htmlPath, html);
        Debug.Log("[FlipStrikeBuilder] Wrote responsive 16:9 WebGL index.html");
    }

    private static void ConfigureProjectSettings()
    {
        PlayerSettings.companyName = "FlipStrike";
        PlayerSettings.productName = "Flip Strike";
        PlayerSettings.defaultScreenWidth = 1920;
        PlayerSettings.defaultScreenHeight = 1080;
        PlayerSettings.runInBackground = true;
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
        PlayerSettings.WebGL.decompressionFallback = true;
        PlayerSettings.WebGL.dataCaching = true;
        PlayerSettings.WebGL.template = "APPLICATION:Default";
    }

    // ---------- Google Fonts -> TMP_FontAsset ----------
    private static TMP_FontAsset GetOrCreateTmpFont(string ttfName, string assetName)
    {
        string assetPath = $"{FontDir}/{assetName}.asset";
        TMP_FontAsset existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
        if (existing != null) return existing;

        string ttfPath = $"{FontDir}/{ttfName}.ttf";
        Font sourceFont = AssetDatabase.LoadAssetAtPath<Font>(ttfPath);
        if (sourceFont == null)
        {
            Debug.LogWarning("[FlipStrikeBuilder] Font TTF not found at: " + ttfPath);
            return null;
        }

        TMP_FontAsset tmpFont = TMP_FontAsset.CreateFontAsset(sourceFont);
        if (tmpFont == null)
        {
            Debug.LogWarning("[FlipStrikeBuilder] Failed to create TMP_FontAsset from: " + ttfPath);
            return null;
        }

        tmpFont.name = assetName;
        AssetDatabase.CreateAsset(tmpFont, assetPath);

        if (tmpFont.atlasTexture != null)
        {
            tmpFont.atlasTexture.name = assetName + " Atlas";
            AssetDatabase.AddObjectToAsset(tmpFont.atlasTexture, tmpFont);
        }
        if (tmpFont.material != null)
        {
            tmpFont.material.name = assetName + " Material";
            AssetDatabase.AddObjectToAsset(tmpFont.material, tmpFont);
        }

        // Pre-populate ASCII + key punctuation characters so WebGL needs zero dynamic lookups
        tmpFont.TryAddCharacters("ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789 /+-×•|![]()–:.,%?");
        EditorUtility.SetDirty(tmpFont);
        AssetDatabase.SaveAssets();
        return tmpFont;
    }

    private static TMP_FontAsset FindFallbackTmpFont()
    {
        string[] guids = AssetDatabase.FindAssets("LiberationSans t:TMP_FontAsset");
        if (guids.Length > 0) return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(guids[0]));
        guids = AssetDatabase.FindAssets("t:TMP_FontAsset");
        if (guids.Length > 0) return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(guids[0]));
        return null;
    }

    // ---------- Procedural Art Generators ----------
    private static void GenerateAllSprites()
    {
        SavePng(ArtDir + "/Target_Bullseye.png", MakeBullseye(512));
        SavePng(ArtDir + "/Target_SheenRing.png", MakeSheenRing(512));
        SavePng(ArtDir + "/FX_RippleRing.png", MakeRing(256, 0.78f, 0.96f));
        SavePng(ArtDir + "/FX_Droplet.png", MakeSoftCircle(64));
        SavePng(ArtDir + "/UI_Circle.png", MakeSolidCircle(128));
        SavePng(ArtDir + "/UI_CircleOutline.png", MakeRing(128, 0.85f, 0.99f));
        SavePng(ArtDir + "/UI_RoundedCard.png", MakeRoundedRect(128, 28));
        SavePng(ArtDir + "/UI_BottleIcon.png", MakeBottleIcon(128));
        SavePng(ArtDir + "/UI_CheckIcon.png", MakeCheckIcon(96));
        SavePng(ArtDir + "/UI_LockIcon.png", MakeLockIcon(96));
        SavePng(ArtDir + "/UI_GlowHalo.png", MakeRadialGlow(256));
        SavePng(ArtDir + "/UI_StarEmblem.png", MakeStarIcon(128));
    }

    private static Texture2D MakeBullseye(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        float c = (size - 1) * 0.5f;
        Color navy = new Color(0.02f, 0.09f, 0.22f, 1f);
        Color redOrange = new Color(1f, 0.27f, 0.13f, 1f);
        Color white = new Color(1f, 1f, 1f, 1f);
        Color gold = new Color(1f, 0.83f, 0.16f, 1f);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x - c) / c;
                float dy = (y - c) / c;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                if (d > 1.0f) { tex.SetPixel(x, y, Color.clear); continue; }

                Color col;
                if (d > 0.90f) col = navy;
                else if (d > 0.68f) col = redOrange;
                else if (d > 0.46f) col = white;
                else if (d > 0.24f) col = gold;
                else col = redOrange;

                float lightDot = Mathf.Clamp01((-dx * 0.6f + dy * 0.8f));
                col = Color.Lerp(col, Color.white, lightDot * 0.14f);
                col.a = Mathf.Clamp01((1.0f - d) * 70f);
                tex.SetPixel(x, y, col);
            }
        }
        tex.Apply();
        return tex;
    }

    private static Texture2D MakeSheenRing(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        float c = (size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x - c) / c;
                float dy = (y - c) / c;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float ang = Mathf.Atan2(dy, dx);
                float band = Mathf.Exp(-Mathf.Pow((d - 0.93f) / 0.025f, 2f));
                float arc1 = Mathf.Clamp01(Mathf.Cos(ang - 1.2f) * 1.8f - 0.5f);
                float arc2 = Mathf.Clamp01(Mathf.Cos(ang + 1.9f) * 2.2f - 0.9f);
                tex.SetPixel(x, y, new Color(1f, 0.98f, 0.88f, band * Mathf.Max(arc1, arc2 * 0.7f)));
            }
        }
        tex.Apply();
        return tex;
    }

    private static Texture2D MakeRing(int size, float innerR, float outerR)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        float c = (size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(c, c)) / c;
                float aOuter = Mathf.Clamp01((outerR - d) * 38f);
                float aInner = Mathf.Clamp01((d - innerR) * 38f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, aOuter * aInner));
            }
        }
        tex.Apply();
        return tex;
    }

    private static Texture2D MakeSolidCircle(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        float c = (size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(c, c)) / c;
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01((0.97f - d) * 40f)));
            }
        }
        tex.Apply();
        return tex;
    }

    private static Texture2D MakeSoftCircle(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        float c = (size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(c, c)) / c;
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Pow(Mathf.Clamp01(1f - d), 1.4f)));
            }
        }
        tex.Apply();
        return tex;
    }

    private static Texture2D MakeRadialGlow(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        float c = (size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(c, c)) / c;
                float a = Mathf.Pow(Mathf.Clamp01(1f - d), 2.3f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }
        tex.Apply();
        return tex;
    }

    private static Texture2D MakeStarIcon(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        float c = (size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x - c) / (c * 0.92f);
                float dy = (y - c) / (c * 0.92f);
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float ang = Mathf.Atan2(dy, dx) - Mathf.PI * 0.5f;
                // 5-pointed star radial profile
                float sector = Mathf.Abs(Mathf.Repeat(ang / (Mathf.PI * 0.4f) + 0.5f, 1f) - 0.5f) * 2f;
                float starR = Mathf.Lerp(0.95f, 0.42f, sector);
                float a = Mathf.Clamp01((starR - r) * 35f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }
        tex.Apply();
        return tex;
    }

    private static Texture2D MakeRoundedRect(int size, int radius)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float px = Mathf.Clamp(x, radius, size - 1 - radius);
                float py = Mathf.Clamp(y, radius, size - 1 - radius);
                float dist = Vector2.Distance(new Vector2(x, y), new Vector2(px, py));
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01((radius - dist) * 1.15f)));
            }
        }
        tex.Apply();
        return tex;
    }

    private static Texture2D MakeBottleIcon(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        for (int y = 0; y < size; y++)
        {
            float v = (float)y / (size - 1);
            for (int x = 0; x < size; x++)
            {
                float u = ((float)x / (size - 1) - 0.5f) * 2f;
                float au = Mathf.Abs(u);
                bool inside = false;
                if (v >= 0.12f && v < 0.22f && au <= 0.36f) inside = true;
                else if (v >= 0.22f && v < 0.42f && au <= 0.37f) inside = true;
                else if (v >= 0.42f && v < 0.56f && au <= Mathf.Lerp(0.37f, 0.30f, Mathf.Sin((v - 0.42f) / 0.14f * Mathf.PI))) inside = true;
                else if (v >= 0.56f && v < 0.72f && au <= Mathf.Lerp(0.37f, 0.18f, Mathf.Pow((v - 0.56f) / 0.16f, 1.4f))) inside = true;
                else if (v >= 0.72f && v < 0.80f && au <= 0.16f) inside = true;
                else if (v >= 0.80f && v <= 0.89f && au <= 0.21f) inside = true;
                if (inside && v >= 0.28f && v <= 0.32f && au <= 0.24f) inside = false;
                tex.SetPixel(x, y, inside ? Color.white : Color.clear);
            }
        }
        tex.Apply();
        return tex;
    }

    private static Texture2D MakeCheckIcon(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Vector2 p1 = new Vector2(0.22f, 0.50f);
        Vector2 p2 = new Vector2(0.42f, 0.28f);
        Vector2 p3 = new Vector2(0.79f, 0.72f);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2((float)x / (size - 1), (float)y / (size - 1));
                float d = Mathf.Min(DistToSegment(p, p1, p2), DistToSegment(p, p2, p3));
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01((0.075f - d) * 60f)));
            }
        }
        tex.Apply();
        return tex;
    }

    private static Texture2D MakeLockIcon(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        for (int y = 0; y < size; y++)
        {
            float v = (float)y / (size - 1);
            for (int x = 0; x < size; x++)
            {
                float u = (float)x / (size - 1);
                float cu = u - 0.5f;
                bool body = (Mathf.Abs(cu) <= 0.28f && v >= 0.16f && v <= 0.56f);
                float shackleD = Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.58f));
                bool shackle = (v >= 0.54f && shackleD >= 0.12f && shackleD <= 0.21f);
                bool keyhole = Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.39f)) < 0.06f
                               || (Mathf.Abs(cu) < 0.03f && v >= 0.28f && v <= 0.39f);
                tex.SetPixel(x, y, ((body || shackle) && !keyhole) ? Color.white : Color.clear);
            }
        }
        tex.Apply();
        return tex;
    }

    private static float DistToSegment(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 ab = b - a;
        float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
        return Vector2.Distance(p, a + ab * t);
    }

    private static void SavePng(string path, Texture2D tex)
    {
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
    }

    private static void ConfigureSpriteImporters()
    {
        string[] files = Directory.GetFiles(ArtDir, "*.png");
        foreach (string f in files)
        {
            string assetPath = f.Replace("\\", "/");
            TextureImporter imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (imp == null) continue;
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.spritePixelsPerUnit = 100f;
            imp.mipmapEnabled = false;
            imp.alphaIsTransparency = true;
            if (assetPath.EndsWith("UI_RoundedCard.png"))
            {
                imp.spriteBorder = new Vector4(30f, 30f, 30f, 30f);
            }
            imp.SaveAndReimport();
        }
    }

    // ---------- Prefab Factories ----------
    private static void CreateRipplePrefab(Sprite spRipple)
    {
        GameObject obj = CreateUIObject("RippleFX", null);
        obj.GetComponent<RectTransform>().sizeDelta = new Vector2(100f, 100f);
        Image img = obj.AddComponent<Image>();
        img.sprite = spRipple;
        img.raycastTarget = false;
        PrefabUtility.SaveAsPrefabAsset(obj, PrefabDir + "/RippleFX.prefab");
        Object.DestroyImmediate(obj);
    }

    private static void CreateDropletPrefab(Sprite spDroplet)
    {
        GameObject obj = CreateUIObject("DropletFX", null);
        obj.GetComponent<RectTransform>().sizeDelta = new Vector2(18f, 18f);
        Image img = obj.AddComponent<Image>();
        img.sprite = spDroplet;
        img.raycastTarget = false;
        PrefabUtility.SaveAsPrefabAsset(obj, PrefabDir + "/DropletFX.prefab");
        Object.DestroyImmediate(obj);
    }

    private static void CreatePopupPrefab(TMP_FontAsset font)
    {
        GameObject obj = CreateUIObject("PopupFX", null);
        obj.GetComponent<RectTransform>().sizeDelta = new Vector2(520f, 118f);
        TextMeshProUGUI txt = obj.AddComponent<TextMeshProUGUI>();
        if (font != null) txt.font = font;
        txt.text = "+100";
        txt.fontSize = 72;
        txt.characterSpacing = 1.5f;
        txt.alignment = TextAlignmentOptions.Center;
        txt.raycastTarget = false;
        ApplyTextOutline(txt, new Color(0.02f, 0.08f, 0.18f, 1f), 0.24f);
        PrefabUtility.SaveAsPrefabAsset(obj, PrefabDir + "/PopupFX.prefab");
        Object.DestroyImmediate(obj);
    }

    private static void CreateFlipSlotPrefab(Sprite spCircle, Sprite spOutline, Sprite spBottle)
    {
        GameObject root = CreateUIObject("FlipSlot", null);
        root.GetComponent<RectTransform>().sizeDelta = new Vector2(92f, 92f);

        Image bg = root.AddComponent<Image>();
        bg.sprite = spCircle;
        bg.color = new Color(0.06f, 0.16f, 0.30f, 0.72f);
        bg.raycastTarget = false;

        GameObject ringObj = CreateUIObject("GlowRing", root.transform);
        StretchFull(ringObj.GetComponent<RectTransform>());
        Image ring = ringObj.AddComponent<Image>();
        ring.sprite = spOutline;
        ring.color = new Color(1f, 1f, 1f, 0.32f);
        ring.raycastTarget = false;

        GameObject iconObj = CreateUIObject("BottleIcon", root.transform);
        SetAnchored(iconObj.GetComponent<RectTransform>(), Vector2.zero, new Vector2(62f, 62f));
        Image icon = iconObj.AddComponent<Image>();
        icon.sprite = spBottle;
        icon.preserveAspect = true;
        icon.color = new Color(1f, 1f, 1f, 0.35f);
        icon.raycastTarget = false;

        FlipSlotUI slot = root.AddComponent<FlipSlotUI>();
        SetRef(slot, "backgroundCircle", bg);
        SetRef(slot, "glowRing", ring);
        SetRef(slot, "iconImage", icon);

        PrefabUtility.SaveAsPrefabAsset(root, PrefabDir + "/FlipSlot.prefab");
        Object.DestroyImmediate(root);
    }

    // ---------- Helpers ----------
    private static GameObject CreateSportyBadge(string name, RectTransform parent, Sprite spCard, Color bgColor, Color accentColor,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 size)
    {
        GameObject obj = CreateCard(name, parent, spCard, bgColor, anchorMin, anchorMax, pivot, pos, size);
        // Subtle drop shadow
        GameObject sh = CreateCard("DropShadow", obj.GetComponent<RectTransform>(), spCard, new Color(0f, 0f, 0f, 0.34f),
            Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        sh.transform.SetAsFirstSibling();
        RectTransform shRT = sh.GetComponent<RectTransform>();
        shRT.offsetMin = new Vector2(-2f, -6f);
        shRT.offsetMax = new Vector2(2f, -2f);
        // Top crisp colored accent strip
        AddTopAccentBar(obj.GetComponent<RectTransform>(), accentColor, size.x - 44f);
        return obj;
    }

    private static void AddTopAccentBar(RectTransform parent, Color color, float width)
    {
        GameObject bar = CreateUIObject("TopAccentBar", parent);
        RectTransform rt = bar.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 1f);
        rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = new Vector2(0f, 0f);
        rt.sizeDelta = new Vector2(Mathf.Min(width, width), 6f);
        Image img = bar.AddComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
    }

    private static Sprite LoadSprite(string fileName)
    {
        string path = ArtDir + "/" + fileName;
        Sprite s = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (s == null)
        {
            Object[] all = AssetDatabase.LoadAllAssetsAtPath(path);
            foreach (Object o in all) { if (o is Sprite sp) { s = sp; break; } }
        }
        if (s == null) Debug.LogError("[FlipStrikeBuilder] FAILED to load Sprite at: " + path);
        return s;
    }

    private static GameObject CreateUIObject(string name, Transform parent)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform));
        if (parent != null) obj.transform.SetParent(parent, false);
        return obj;
    }

    private static GameObject CreateCard(string name, RectTransform parent, Sprite spCard, Color color,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 size)
    {
        GameObject obj = CreateUIObject(name, parent);
        RectTransform rt = obj.GetComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = pivot;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        Image img = obj.AddComponent<Image>();
        img.sprite = spCard;
        img.type = Image.Type.Sliced;
        img.color = color;
        img.raycastTarget = false;
        return obj;
    }

    private static TMP_Text CreateText(string name, Transform parent, TMP_FontAsset font, string text,
        float fontSize, FontStyles style, Color color, TextAlignmentOptions align, float charSpacing)
    {
        GameObject obj = CreateUIObject(name, parent);
        TextMeshProUGUI tmp = obj.AddComponent<TextMeshProUGUI>();
        if (font != null) tmp.font = font;
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.fontStyle = style;
        tmp.characterSpacing = charSpacing;
        tmp.color = color;
        tmp.alignment = align;
        tmp.raycastTarget = false;
        return tmp;
    }

    private static void ApplyTextOutline(TMP_Text tmp, Color color, float width)
    {
        if (tmp == null || tmp.font == null || tmp.fontSharedMaterial == null) return;
        tmp.outlineWidth = width;
        tmp.outlineColor = color;
    }

    private static void PlaceBand(RectTransform rt, float yMin, float yMax)
    {
        rt.anchorMin = new Vector2(0f, yMin);
        rt.anchorMax = new Vector2(1f, yMax);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    private static void StretchFull(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        rt.localScale = Vector3.one;
    }

    private static void SetAnchored(RectTransform rt, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
    }

    private static void SetRef(Object target, string fieldName, Object value)
    {
        SerializedObject so = new SerializedObject(target);
        SerializedProperty sp = so.FindProperty(fieldName);
        if (sp != null)
        {
            sp.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
        else
        {
            Debug.LogWarning($"[FlipStrikeBuilder] Property not found: {target.GetType().Name}.{fieldName}");
        }
    }

    private static void SetArrayRef(Object target, string fieldName, Object[] values)
    {
        SerializedObject so = new SerializedObject(target);
        SerializedProperty sp = so.FindProperty(fieldName);
        if (sp != null)
        {
            sp.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
            {
                sp.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }
        else
        {
            Debug.LogWarning($"[FlipStrikeBuilder] Array property not found: {target.GetType().Name}.{fieldName}");
        }
    }

    private static void EnsureFolder(string path)
    {
        if (!AssetDatabase.IsValidFolder(path))
        {
            string parent = Path.GetDirectoryName(path)?.Replace("\\", "/");
            string name = Path.GetFileName(path);
            if (!string.IsNullOrEmpty(parent) && !string.IsNullOrEmpty(name))
            {
                AssetDatabase.CreateFolder(parent, name);
            }
        }
    }
}
