using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

// Membuat prefab overlay Settings dan How to Play SEKALI di Assets/MazeRivals/Resources/UI.
// Setelah ada, prefab tidak pernah ditimpa: edit tampilannya langsung di Unity. Skrip hanya membaca referensi yang diserialisasi.
public static class OverlayPrefabBuilder
{
    const string Dir = "Assets/MazeRivals/Resources/UI";
    public const string SettingsPath = Dir + "/SettingsOverlay.prefab";
    public const string HowToPath = Dir + "/HowToPlayOverlay.prefab";
    const string RoundPath = Dir + "/ui_round.png";

    const float TrackW = 380f;
    const float FillW = 372f;

    [MenuItem("Tools/Maze Rivals/Buat Prefab Overlay (Settings, How to Play)", priority = 65)]
    public static void BuildAll() => BuildAll(false);

    // Setel ulang prefab overlay ke desain awal. MENIMPA edit manual, jadi hanya lewat menu terpisah ini.
    [MenuItem("Tools/Maze Rivals/Buat Ulang Prefab Overlay (menimpa edit manual)", priority = 67)]
    static void Rebuild() => BuildAll(true);

    static void BuildAll(bool overwrite)
    {
        EnsureDir();
        if (overwrite) { AssetDatabase.DeleteAsset(SettingsPath); AssetDatabase.DeleteAsset(HowToPath); }
        if (AssetDatabase.LoadAssetAtPath<GameObject>(SettingsPath) == null) Save(BuildSettings(), SettingsPath);
        else Debug.Log("Prefab Settings sudah ada, dilewati: " + SettingsPath);
        if (AssetDatabase.LoadAssetAtPath<GameObject>(HowToPath) == null) Save(BuildHowTo(), HowToPath);
        else Debug.Log("Prefab How to Play sudah ada, dilewati: " + HowToPath);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
    }

    // Menambahkan tombol How to Play dan Settings ke Pause Menu di GameUI_Canvas.prefab (prefab lama yang belum punya).
    // Aman dijalankan berulang.
    [MenuItem("Tools/Maze Rivals/Tambah Tombol How to Play dan Settings ke Pause Menu", priority = 66)]
    public static void UpgradePause()
    {
        const string path = "Assets/MazeRivals/Prefabs/GameUI_Canvas.prefab";
        if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null) { Debug.LogWarning("GameUI_Canvas.prefab tidak ditemukan."); return; }
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var pause = root.GetComponentInChildren<PauseMenuUI>(true);
            if (pause == null) { Debug.LogWarning("PauseMenuUI tidak ada di GameUI_Canvas."); return; }
            var so = new SerializedObject(pause);
            var restart = so.FindProperty("restartButton").objectReferenceValue as Button;
            var menu = so.FindProperty("mainMenuButton").objectReferenceValue as Button;
            if (restart == null || menu == null) { Debug.LogWarning("Tombol Restart/Main Menu belum terpasang di PauseMenuUI."); return; }

            bool changed = false;
            changed |= EnsurePauseButton(so, "howToButton", restart, menu, "Btn_HowToPlay", "How to Play");
            changed |= EnsurePauseButton(so, "settingsButton", restart, menu, "Btn_Settings", "Settings");
            if (changed)
            {
                so.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, path);
                Debug.Log("Pause Menu diperbarui: tombol How to Play dan Settings ditambahkan.");
            }
            else Debug.Log("Pause Menu sudah punya tombol How to Play dan Settings.");
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    static bool EnsurePauseButton(SerializedObject so, string field, Button template, Button before, string name, string label)
    {
        var prop = so.FindProperty(field);
        if (prop.objectReferenceValue != null) return false;
        var b = Object.Instantiate(template, template.transform.parent);
        b.name = name;
        var text = b.GetComponentInChildren<TMP_Text>(true);
        if (text != null) text.text = label;
        b.transform.SetSiblingIndex(before.transform.GetSiblingIndex());
        prop.objectReferenceValue = b;
        return true;
    }

    static void EnsureDir()
    {
        if (!AssetDatabase.IsValidFolder("Assets/MazeRivals/Resources")) AssetDatabase.CreateFolder("Assets/MazeRivals", "Resources");
        if (!AssetDatabase.IsValidFolder(Dir)) AssetDatabase.CreateFolder("Assets/MazeRivals/Resources", "UI");
    }

    static void Save(GameObject root, string path)
    {
        FixRuntimeSprites(root);
        PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
        Debug.Log("Prefab overlay dibuat: " + path + ". Edit prefab ini sesukamu; builder tidak akan menimpanya.");
    }

    // UiKit.Round dibuat saat runtime (bukan aset). Simpan sebagai PNG sekali, lalu pakai aset itu di prefab.
    static Sprite RoundAsset()
    {
        var existing = AssetDatabase.LoadAssetAtPath<Sprite>(RoundPath);
        if (existing != null) return existing;

        var tex = UiKit.Round.texture;
        System.IO.File.WriteAllBytes(RoundPath, tex.EncodeToPNG());
        AssetDatabase.ImportAsset(RoundPath, ImportAssetOptions.ForceSynchronousImport);
        var imp = (TextureImporter)AssetImporter.GetAtPath(RoundPath);
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Single;
        imp.spriteBorder = new Vector4(24, 24, 24, 24);
        imp.spritePixelsPerUnit = 100f;
        imp.alphaIsTransparency = true;
        imp.mipmapEnabled = false;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(RoundPath);
    }

    static void FixRuntimeSprites(GameObject root)
    {
        var round = UiKit.Round;
        Sprite asset = null;
        foreach (var img in root.GetComponentsInChildren<Image>(true))
        {
            if (img.sprite != round) continue;
            if (asset == null) asset = RoundAsset();
            img.sprite = asset;
        }
    }

    static void Assign(Object target, string field, Object value)
    {
        var so = new SerializedObject(target);
        var p = so.FindProperty(field);
        if (p == null) { Debug.LogWarning("Field '" + field + "' tidak ditemukan di " + target.GetType().Name); return; }
        p.objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static GameObject NewOverlayRoot(string name, int order, out RectTransform panelContent, Vector2 panelSize)
    {
        var canvas = UiKit.NewCanvas(name, order, null);
        var dim = UiKit.Fill(canvas.transform, "Scrim", new Color(UiKit.Night.r, UiKit.Night.g, UiKit.Night.b, 0.7f), new Vector2(4000, 3000), Vector2.zero, false);
        dim.raycastTarget = true;
        panelContent = UiKit.Panel(canvas.transform, "Panel", panelSize, Vector2.zero, UiKit.Cream);
        return canvas.gameObject;
    }

    // ================================================================
    // Settings
    // ================================================================

    struct RowDef
    {
        public string label, header;
        public SettingsOverlay.Field field;
        public Color accent;
        public int kind; // 0 header, 1 input, 2 slider, 3 toggle, 4 button
    }

    static GameObject BuildSettings()
    {
        var root = NewOverlayRoot("SettingsOverlay", 900, out RectTransform panel, new Vector2(1180, 1090));
        UiKit.Text(panel, "Title", "SETTINGS", 92, UiKit.Ink, new Vector2(900, 110), new Vector2(0, 440), TextAlignmentOptions.Center, false, true);

        var defs = new List<RowDef>
        {
            H("PLAYER A", UiKit.Orange),
            R("Nickname", SettingsOverlay.Field.NameA, 1, UiKit.Gold),
            R("Sensitivity", SettingsOverlay.Field.SensA, 2, UiKit.Orange),
            H("PLAYER B", UiKit.Pink),
            R("Nickname", SettingsOverlay.Field.NameB, 1, UiKit.Gold),
            R("Sensitivity", SettingsOverlay.Field.SensB, 2, UiKit.Pink),
            H("AUDIO & DISPLAY", UiKit.Sky),
            R("Music", SettingsOverlay.Field.Music, 2, UiKit.Sky),
            R("Sound FX", SettingsOverlay.Field.Sfx, 2, UiKit.Sky),
            R("Master", SettingsOverlay.Field.Master, 2, UiKit.Sky),
            R("Fullscreen", SettingsOverlay.Field.Fullscreen, 3, UiKit.Gold),
            R("Reset to default", SettingsOverlay.Field.Reset, 4, UiKit.Pink),
            R("Reset tutorial (DEV)", SettingsOverlay.Field.ResetTutorial, 4, UiKit.Gold),
            R("Back", SettingsOverlay.Field.Back, 4, UiKit.Success),
        };

        var rows = new List<SettingsOverlay.Row>();
        float y = 380f;
        foreach (var d in defs)
        {
            float h = d.kind == 0 ? 52f : d.kind == 4 ? 60f : 54f;
            y -= h * 0.5f;
            var row = BuildRow(panel, d, y, h);
            if (row != null) rows.Add(row);
            y -= h * 0.5f + 5f;
        }
        UiKit.Text(panel, "Hint", "Up/Down select    Left/Right change    Enter confirm    Esc back", 24, UiKit.InkSoft, new Vector2(1000, 36), new Vector2(0, -490));

        var comp = root.AddComponent<SettingsOverlay>();
        var so = new SerializedObject(comp);
        var arr = so.FindProperty("rows");
        arr.arraySize = rows.Count;
        for (int i = 0; i < rows.Count; i++)
        {
            var e = arr.GetArrayElementAtIndex(i);
            var r = rows[i];
            e.FindPropertyRelative("field").enumValueIndex = (int)r.field;
            e.FindPropertyRelative("highlight").objectReferenceValue = r.highlight;
            e.FindPropertyRelative("valueText").objectReferenceValue = r.valueText;
            e.FindPropertyRelative("fill").objectReferenceValue = r.fill;
            e.FindPropertyRelative("handle").objectReferenceValue = r.handle;
            e.FindPropertyRelative("toggle").objectReferenceValue = r.toggle;
            e.FindPropertyRelative("knob").objectReferenceValue = r.knob;
        }
        so.ApplyModifiedPropertiesWithoutUndo();
        return root;
    }

    static RowDef H(string text, Color c) => new RowDef { header = text, accent = c, kind = 0 };
    static RowDef R(string label, SettingsOverlay.Field f, int kind, Color accent) => new RowDef { label = label, field = f, kind = kind, accent = accent };

    static SettingsOverlay.Row BuildRow(RectTransform panel, RowDef d, float y, float h)
    {
        if (d.kind == 0)
        {
            UiKit.Chip(panel, d.header, d.accent, UiKit.Night, new Vector2(-360f, y), 26f);
            return null;
        }

        var row = new SettingsOverlay.Row { field = d.field };
        var clear = new Color(1f, 0.82f, 0.25f, 0f);

        if (d.kind == 4)
        {
            row.highlight = UiKit.Fill(panel, "Row_" + d.label, clear, new Vector2(520f, h + 10f), new Vector2(0f, y));
            UiKit.ButtonBox(row.highlight.transform, d.label.ToUpperInvariant(), d.accent, new Vector2(460f, h), Vector2.zero, 32f);
            return row;
        }

        row.highlight = UiKit.Fill(panel, "Row_" + d.label, clear, new Vector2(1060f, h), new Vector2(0f, y));
        var t = row.highlight.transform;
        UiKit.Text(t, "Label", d.label, 32, UiKit.Ink, new Vector2(360f, h), new Vector2(-310f, 0f), TextAlignmentOptions.Left);
        var sk = UiKit.Skin;

        if (d.kind == 2)
        {
            var track = UiKit.Sprite_(t, "Track", sk != null ? sk.sliderTrack : null, UiKit.Ink, new Vector2(TrackW, 18f), new Vector2(110f, 0f));
            row.fill = UiKit.Sprite_(track.transform, "Fill", sk != null ? sk.sliderFill : null, d.accent, new Vector2(FillW, 10f), Vector2.zero);
            row.fill.rectTransform.pivot = new Vector2(0f, 0.5f);
            row.fill.rectTransform.anchoredPosition = new Vector2(-FillW * 0.5f, 0f);
            row.handle = UiKit.Sprite_(track.transform, "Handle", sk != null ? sk.sliderHandle : null, Color.white, new Vector2(40f, 44f), Vector2.zero, false).rectTransform;
            row.valueText = UiKit.Text(t, "Value", "", 32, UiKit.Ink, new Vector2(150f, h), new Vector2(440f, 0f), TextAlignmentOptions.Right);
        }
        else if (d.kind == 1)
        {
            var box = UiKit.Sprite_(t, "Input", sk != null ? sk.input : null, Color.white, new Vector2(TrackW + 110f, 56f), new Vector2(165f, 0f));
            row.valueText = UiKit.Text(box.transform, "Value", "", 30, UiKit.Ink, new Vector2(TrackW + 70f, 56f), Vector2.zero, TextAlignmentOptions.Left);
        }
        else
        {
            row.toggle = UiKit.Sprite_(t, "Toggle", sk != null ? sk.toggleTrack : null, UiKit.Success, new Vector2(96f, 52f), new Vector2(440f, 0f));
            row.knob = UiKit.Sprite_(row.toggle.transform, "Knob", sk != null ? sk.toggleKnob : null, Color.white, new Vector2(40f, 40f), Vector2.zero, false).rectTransform;
            row.valueText = UiKit.Text(t, "Value", "", 30, UiKit.InkSoft, new Vector2(140f, h), new Vector2(310f, 0f), TextAlignmentOptions.Right);
        }
        return row;
    }

    // ================================================================
    // How to Play
    // ================================================================

    static GameObject BuildHowTo()
    {
        var root = NewOverlayRoot("HowToPlayOverlay", 910, out RectTransform p, new Vector2(1200, 880));
        UiKit.Text(p, "Title", "HOW TO PLAY", 90, UiKit.Ink, new Vector2(900, 110), new Vector2(0, 345), TextAlignmentOptions.Center, false, true);

        var discOuter = UiKit.Fill(p, "Disc", UiKit.Ink, new Vector2(210, 210), new Vector2(0, 175));
        var disc = UiKit.Fill(discOuter.transform, "Fill", UiKit.Pink, new Vector2(192, 192), Vector2.zero);
        var icon = UiKit.Sprite_(disc.transform, "Icon", null, UiKit.Ink, new Vector2(120, 120), Vector2.zero, false);
        var title = UiKit.Text(p, "Step", "1.  TABLE", 84, UiKit.Ink, new Vector2(900, 110), new Vector2(0, 22), TextAlignmentOptions.Center, false, true);
        var body = UiKit.Text(p, "Body", "", 36, UiKit.InkSoft, new Vector2(980, 170), new Vector2(0, -105), TextAlignmentOptions.Center, false);

        var badgeHolder = UiKit.Rect(p, "Badge", new Vector2(600, 70), new Vector2(0, -235));
        UiKit.Chip(badgeHolder, "R Shift = BOOST", UiKit.Gold, UiKit.Ink, Vector2.zero, 30f);
        var badgeText = badgeHolder.GetComponentInChildren<TMP_Text>(true);

        var dots = new Image[3];
        for (int i = 0; i < dots.Length; i++)
        {
            var dOuter = UiKit.Fill(p, "Dot" + i, UiKit.Ink, new Vector2(28, 28), new Vector2((i - 1) * 46f, -315));
            dots[i] = UiKit.Fill(dOuter.transform, "Fill", UiKit.Track, new Vector2(18, 18), Vector2.zero);
        }
        UiKit.ButtonBox(p, "SKIP (Esc)", UiKit.Track, new Vector2(330, 88), new Vector2(-200, -385), 32f);
        var next = UiKit.ButtonBox(p, "NEXT", UiKit.Success, new Vector2(330, 88), new Vector2(200, -385), 36f);

        var comp = root.AddComponent<HowToPlayOverlay>();
        Assign(comp, "disc", disc);
        Assign(comp, "icon", icon);
        Assign(comp, "title", title);
        Assign(comp, "body", body);
        Assign(comp, "badgeText", badgeText);
        Assign(comp, "nextText", next.GetComponentInChildren<TMP_Text>(true));
        var so = new SerializedObject(comp);
        var arr = so.FindProperty("dots");
        arr.arraySize = dots.Length;
        for (int i = 0; i < dots.Length; i++) arr.GetArrayElementAtIndex(i).objectReferenceValue = dots[i];
        so.ApplyModifiedPropertiesWithoutUndo();
        return root;
    }
}
