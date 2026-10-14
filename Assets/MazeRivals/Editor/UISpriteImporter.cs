using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

// Mengatur import sprite UI (tamiauw-ui-png-v1) sesuai README: tipe Sprite, tanpa mipmap, dan batas 9-slice.
// Hanya berlaku saat sprite PERTAMA kali diimpor (atau lewat menu Reimport), jadi setting manual tidak tertimpa.
public class UISpriteImporter : AssetPostprocessor
{
    const string Root = "Assets/2D/tamiauw-ui-png-v1/";

    // Batas 9-slice untuk set 1x: kiri, kanan, atas, bawah (px). Set 2x memakai nilai x2.
    static readonly Dictionary<string, int[]> Borders = new Dictionary<string, int[]>
    {
        { "ui_panel_hud",     new[] { 36, 36, 36, 42 } },
        { "ui_panel_modal",   new[] { 56, 56, 56, 68 } },
        { "ui_button",        new[] { 32, 32, 32, 39 } },
        { "ui_bar_frame",     new[] { 24, 24, 22, 22 } },
        { "ui_badge",         new[] { 24, 24, 20, 24 } },
        { "ui_banner",        new[] { 56, 56, 48, 60 } },
        { "ui_keycap",        new[] { 18, 18, 18, 23 } },
        { "ui_input",         new[] { 24, 24, 24, 24 } },
        { "ui_slider_track",  new[] { 10, 10, 0, 0 } },
        { "ui_slider_fill",   new[] { 6, 6, 0, 0 } },
        { "ui_toggle_track",  new[] { 26, 26, 0, 0 } },
        { "ui_card_level",    new[] { 40, 40, 40, 48 } },
        { "ui_mask_thumb",    new[] { 20, 20, 20, 20 } },
    };

    static bool _forceApply;

    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(Root) || !assetPath.EndsWith(".png")) return;
        if (!_forceApply && !assetImporter.importSettingsMissing) return;

        var importer = (TextureImporter)assetImporter;
        bool is2x = assetPath.Contains("/2x/");
        string name = Path.GetFileNameWithoutExtension(assetPath);

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.filterMode = FilterMode.Bilinear;
        importer.spritePixelsPerUnit = is2x ? 200f : 100f;

        var settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spriteMeshType = SpriteMeshType.FullRect;
        importer.SetTextureSettings(settings);

        if (Borders.TryGetValue(name, out int[] b))
        {
            int m = is2x ? 2 : 1;
            // Urutan Unity: (kiri, bawah, kanan, atas).
            importer.spriteBorder = new Vector4(b[0] * m, b[3] * m, b[1] * m, b[2] * m);
        }
    }

    [MenuItem("Tools/Maze Rivals/Reimport UI Sprites (reset setting)", priority = 70)]
    static void ReimportAll()
    {
        if (!EditorUtility.DisplayDialog("Reimport UI Sprites",
            "Semua sprite di " + Root + " akan diimpor ulang dengan setting dari README. " +
            "Perubahan manual pada setting import (border, tipe) akan hilang. Lanjutkan?", "Reimport", "Batal"))
            return;

        _forceApply = true;
        try
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Root.TrimEnd('/') }))
                AssetDatabase.ImportAsset(AssetDatabase.GUIDToAssetPath(guid), ImportAssetOptions.ForceUpdate);
        }
        finally
        {
            _forceApply = false;
        }
        Debug.Log("UI sprites diimpor ulang.");
    }
}
