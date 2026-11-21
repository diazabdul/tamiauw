using TMPro;
using UnityEditor;
using UnityEngine;

// Membuat dan mengisi Assets/MazeRivals/Resources/UiSkin.asset otomatis (tanpa menu), supaya overlay kode memakai sprite Figma.
public static class UiSkinBuilder
{
    const string Dir = "Assets/MazeRivals/Resources";
    const string Path = Dir + "/UiSkin.asset";
    const string Sprites = "Assets/2D/tamiauw-ui-png-v1/1x/";

    [InitializeOnLoadMethod]
    static void Auto() => EditorApplication.delayCall += () => Build(false);

    [MenuItem("Tools/Maze Rivals/Rebuild UI Skin", priority = 71)]
    static void Manual() => Build(true);

    static void Build(bool log)
    {
        if (!AssetDatabase.IsValidFolder(Dir)) AssetDatabase.CreateFolder("Assets/MazeRivals", "Resources");
        var skin = AssetDatabase.LoadAssetAtPath<UiSkin>(Path);
        bool created = skin == null;
        if (created) { skin = ScriptableObject.CreateInstance<UiSkin>(); AssetDatabase.CreateAsset(skin, Path); }

        bool changed = created;
        changed |= Set(ref skin.panelModal, "ui_panel_modal");
        changed |= Set(ref skin.button, "ui_button");
        changed |= Set(ref skin.badge, "ui_badge");
        changed |= Set(ref skin.keycap, "ui_keycap");
        changed |= Set(ref skin.input, "ui_input");
        changed |= Set(ref skin.banner, "ui_banner");
        changed |= Set(ref skin.sliderTrack, "ui_slider_track");
        changed |= Set(ref skin.sliderFill, "ui_slider_fill");
        changed |= Set(ref skin.sliderHandle, "ui_slider_handle");
        changed |= Set(ref skin.toggleTrack, "ui_toggle_track");
        changed |= Set(ref skin.toggleKnob, "ui_toggle_knob");
        changed |= Set(ref skin.iconTable, "ui_icon_table");
        changed |= Set(ref skin.iconBall, "ui_icon_ball");
        changed |= Set(ref skin.iconTrap, "ui_icon_trap");
        changed |= Set(ref skin.iconBoost, "ui_icon_boost");
        changed |= Set(ref skin.iconFlag, "ui_icon_flag");
        changed |= Set(ref skin.iconTimer, "ui_icon_timer");
        changed |= Set(ref skin.iconPaw, "ui_icon_paw");
        if (skin.displayFont == null) { skin.displayFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Font/LilitaOne-Regular SDF.asset"); changed |= skin.displayFont != null; }
        if (skin.bodyFont == null) { skin.bodyFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Font/Fredoka-VariableFont_wdth,wght SDF.asset"); changed |= skin.bodyFont != null; }

        if (changed)
        {
            EditorUtility.SetDirty(skin);
            AssetDatabase.SaveAssets();
            if (log || created) Debug.Log("UiSkin diperbarui di " + Path);
        }
    }

    static bool Set(ref Sprite field, string name)
    {
        if (field != null) return false;
        field = AssetDatabase.LoadAssetAtPath<Sprite>(Sprites + name + ".png");
        return field != null;
    }
}
