using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Automatically ensures essential UI/TMP/Water shaders are included in WebGL builds
/// (prevents pink/magenta #FF00FF missing-shader boxes on WebGL / itch.io).
/// </summary>
[InitializeOnLoad]
public static class FlipStrikeAutoFix
{
    private const string RepairVersionKey = "FlipStrike_BuildVersion_v6_WebGLShaderFix";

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

        // Always verify essential shaders are in GraphicsSettings -> Always Included Shaders
        FlipStrikeBuilder.EnsureEssentialShadersIncluded();

        var imp = AssetImporter.GetAtPath("Assets/Art/Target_Bullseye.png") as TextureImporter;
        bool badMode = imp != null && imp.spriteImportMode != SpriteImportMode.Single;

        bool missingSceneSprite = false;
        var bullseyeObj = GameObject.Find("BullseyeSprite");
        if (bullseyeObj != null)
        {
            var img = bullseyeObj.GetComponent<Image>();
            if (img != null && img.sprite == null) missingSceneSprite = true;
        }

        if (badMode || missingSceneSprite)
        {
            Debug.Log("[FlipStrikeAutoFix] Rebuilding scene & assets cleanly...");
            FlipStrikeBuilder.BuildProject();
        }

        if (!EditorPrefs.GetBool(RepairVersionKey, false))
        {
            EditorPrefs.SetBool(RepairVersionKey, true);
            Debug.Log("[FlipStrikeAutoFix] v6 WebGL shader fix applied (UI/Default + Sprites/Default + TMP added to AlwaysIncludedShaders). Ready to rebuild WebGL!");
        }
    }
}
