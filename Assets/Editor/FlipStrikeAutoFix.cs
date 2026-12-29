using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Automatically rebuilds the FlipStrike scene & assets once in Edit Mode whenever
/// sprites are mis-imported or the upgraded sporty Google Fonts / Level Complete UI
/// haven't been baked into the scene yet.
/// </summary>
[InitializeOnLoad]
public static class FlipStrikeAutoFix
{
    private const string RepairVersionKey = "FlipStrike_BuildVersion_v5_SportyCompetitive";

    static FlipStrikeAutoFix()
    {
        EditorApplication.delayCall += CheckAndFix;
        EditorApplication.playModeStateChanged += OnPlayModeChanged;
    }

    private static void OnPlayModeChanged(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.EnteredEditMode)
        {
            EditorApplication.delayCall += CheckAndFix;
        }
    }

    private static void CheckAndFix()
    {
        if (Application.isBatchMode) return;
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;

        var imp = AssetImporter.GetAtPath("Assets/Art/Target_Bullseye.png") as TextureImporter;
        bool badMode = imp != null && imp.spriteImportMode != SpriteImportMode.Single;

        bool missingSceneSprite = false;
        var bullseyeObj = GameObject.Find("BullseyeSprite");
        if (bullseyeObj != null)
        {
            var img = bullseyeObj.GetComponent<Image>();
            if (img != null && img.sprite == null) missingSceneSprite = true;
        }

        bool needsUiUpgrade = !EditorPrefs.GetBool(RepairVersionKey, false);

        if (badMode || missingSceneSprite || needsUiUpgrade)
        {
            EditorPrefs.SetBool(RepairVersionKey, true);
            Debug.Log("[FlipStrikeAutoFix] Applying upgraded sporty Google Fonts + redesigned Level Complete UI...");
            FlipStrikeBuilder.BuildProject();
            Debug.Log("[FlipStrikeAutoFix] DONE! Upgraded Russo One & Barlow Condensed fonts and Level Complete UI are live. Press Play!");
        }
    }
}
