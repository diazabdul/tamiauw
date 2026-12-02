using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Menyeragamkan judul, subjudul, dan petunjuk kontrol (hint) di layar menu pada MainMenu_Canvas.prefab yang SUDAH ada:
//  - Judul: krem dengan outline gelap dan bayangan lembut (material TMP disimpan sebagai aset).
//  - Subjudul: dalam pil krem berbingkai gelap.
//  - Hint: satu gaya pil dengan keycap di semua layar, berganti keyboard/controller mengikuti perangkat pemain.
// Gambar hint lama (objek scene "Hint" di Home dan "Hint Image" di Cat Select) dihapus dari scene yang sedang terbuka.
// Aman dijalankan berulang: bagian yang sudah ada dilewati.
public static class MenuStyleBuilder
{
    const string SpriteDir = "Assets/2D/tamiauw-ui-png-v1/1x/";
    const string FxDir = "Assets/MazeRivals/Art/MenuFX";
    const string TitleMaterialPath = FxDir + "/Title_Outline.mat";

    static readonly Color Ink = new Color32(0x2B, 0x1E, 0x3F, 0xFF);
    static readonly Color InkSoft = new Color32(0x6F, 0x5F, 0x86, 0xFF);
    static readonly Color Cream = new Color32(0xFF, 0xF6, 0xE5, 0xFF);
    static readonly Color Orange = new Color32(0xFF, 0x8A, 0x1F, 0xFF);
    static readonly Color Sky = new Color32(0x2E, 0xC5, 0xE8, 0xFF);

    [MenuItem("Tools/Maze Rivals/Rapikan Judul dan Hint Menu (konsisten)", priority = 70)]
    public static void Upgrade()
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(MainMenuPrefabBuilder.PrefabPath) == null)
        {
            Debug.LogWarning("MainMenu_Canvas.prefab belum ada. Jalankan builder menu dulu.");
            return;
        }

        GameObject root = PrefabUtility.LoadPrefabContents(MainMenuPrefabBuilder.PrefabPath);
        bool changed = false;
        try
        {
            var titleMat = EnsureTitleMaterial();
            foreach (var s in new[] { "Screen_TutorialSelect", "Screen_CatSelect", "Screen_LevelSelect" })
                changed |= StyleTitle(root.transform.Find(s), titleMat);
            changed |= SubtitlePill(root.transform.Find("Screen_TutorialSelect"));
            changed |= SubtitlePill(root.transform.Find("Screen_CatSelect"));

            changed |= HomeHint(root.transform.Find("Screen_Home"));
            changed |= NavHint(root.transform.Find("Screen_TutorialSelect"), "watch");
            changed |= NavHint(root.transform.Find("Screen_LevelSelect"), "play");
            changed |= CatHint(root.transform.Find("Screen_CatSelect"));
            changed |= FixIconColors(root.transform);

            if (changed)
            {
                PrefabUtility.SaveAsPrefabAsset(root, MainMenuPrefabBuilder.PrefabPath);
                Debug.Log("Prefab menu diperbarui: judul, subjudul, dan hint seragam.");
            }
            else Debug.Log("Prefab menu sudah memakai gaya judul dan hint seragam. Tidak ada yang diubah.");
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }

        RemoveSceneBitmapHints();
    }

    // ================================================================
    // Judul dan subjudul
    // ================================================================

    static Material EnsureTitleMaterial()
    {
        var existing = AssetDatabase.LoadAssetAtPath<Material>(TitleMaterialPath);
        if (existing != null) return existing;
        var font = UIFonts.Display;
        if (font == null) { Debug.LogWarning("Font display tidak ditemukan, judul tidak diberi outline."); return null; }

        if (!AssetDatabase.IsValidFolder("Assets/MazeRivals/Art")) AssetDatabase.CreateFolder("Assets/MazeRivals", "Art");
        if (!AssetDatabase.IsValidFolder(FxDir)) AssetDatabase.CreateFolder("Assets/MazeRivals/Art", "MenuFX");

        ShaderUtilities.GetShaderPropertyIDs();
        var m = new Material(font.material) { name = "Title_Outline" };
        m.EnableKeyword(ShaderUtilities.Keyword_Outline);
        m.SetColor(ShaderUtilities.ID_OutlineColor, Ink);
        m.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.22f);
        m.SetFloat(ShaderUtilities.ID_OutlineSoftness, 0f);
        m.EnableKeyword(ShaderUtilities.Keyword_Underlay);
        m.SetColor(ShaderUtilities.ID_UnderlayColor, new Color(Ink.r, Ink.g, Ink.b, 0.45f));
        m.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, 0.6f);
        m.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -0.6f);
        m.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0.25f);
        AssetDatabase.CreateAsset(m, TitleMaterialPath);
        return m;
    }

    static bool StyleTitle(Transform screen, Material mat)
    {
        Transform t = screen != null ? screen.Find("Title") : null;
        var tmp = t != null ? t.GetComponent<TMP_Text>() : null;
        if (tmp == null || mat == null) return false;
        if (tmp.fontSharedMaterial == mat && tmp.color == Cream) return false;
        tmp.fontSharedMaterial = mat;
        tmp.color = Cream;
        return true;
    }

    static bool SubtitlePill(Transform screen)
    {
        Transform t = screen != null ? screen.Find("Subtitle") : null;
        var tmp = t != null ? t.GetComponent<TMP_Text>() : null;
        if (tmp == null || screen.Find("Subtitle_Pill") != null) return false;

        float w = tmp.GetPreferredValues(tmp.text, 2000f, 200f).x;
        var rt = (RectTransform)new GameObject("Subtitle_Pill", typeof(RectTransform)).transform;
        rt.SetParent(screen, false);
        var src = (RectTransform)t;
        rt.anchorMin = src.anchorMin;
        rt.anchorMax = src.anchorMax;
        rt.pivot = src.pivot;
        rt.anchoredPosition = src.anchoredPosition;
        rt.sizeDelta = new Vector2(Mathf.Min(1700f, w + 100f), 66f);
        rt.SetSiblingIndex(src.GetSiblingIndex());

        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = Load("ui_badge");
        img.type = img.sprite != null ? Image.Type.Sliced : Image.Type.Simple;
        img.color = Cream;
        img.raycastTarget = false;

        tmp.color = Ink;
        tmp.fontStyle = FontStyles.Bold;
        src.sizeDelta = new Vector2(src.sizeDelta.x, 66f);
        return true;
    }

    // ================================================================
    // Hint
    // ================================================================

    static bool HomeHint(Transform screen)
    {
        if (screen == null || screen.Find("HintBar") != null) return false;
        RetireOldHints(screen);
        BuildBar(screen, "HintBar", true, 0f, 70f, 28f,
            p =>
            {
                p.Key("W"); p.Key("S"); p.Word("or"); p.Icon("ui_icon_arrow_up"); p.Icon("ui_icon_arrow_down"); p.Word("to move");
                p.Sep(); p.Key("Enter"); p.Word("or"); p.Key("Space"); p.Word("to select");
            },
            p =>
            {
                p.Icon("ui_icon_joystick"); p.Word("to move");
                p.Sep(); p.Icon("ui_icon_skill_button"); p.Word("to select");
            });
        return true;
    }

    static bool NavHint(Transform screen, string action)
    {
        if (screen == null || screen.Find("HintBar") != null) return false;
        RetireOldHints(screen);
        BuildBar(screen, "HintBar", true, 0f, 70f, 28f,
            p =>
            {
                p.Key("A"); p.Key("D"); p.Word("or"); p.Icon("ui_icon_arrow_left"); p.Icon("ui_icon_arrow_right"); p.Word("select");
                p.Sep(); p.Key("Enter"); p.Word(action);
                p.Sep(); p.Key("Esc"); p.Word("back");
            },
            p =>
            {
                p.Icon("ui_icon_joystick"); p.Word("select");
                p.Sep(); p.Icon("ui_icon_skill_button"); p.Word(action);
                p.Sep(); p.Key("Stick press"); p.Word("back");
            });
        return true;
    }

    static bool CatHint(Transform screen)
    {
        if (screen == null || screen.Find("HintBar_P1") != null) return false;
        RetireOldHints(screen);
        BuildBar(screen, "HintBar_P1", true, -330f, 70f, 26f,
            p => { p.Badge("1", Orange); p.Key("A"); p.Key("D"); p.Word("Pick"); p.Key("Q"); p.Word("Lock in"); },
            p => { p.Badge("1", Orange); p.Icon("ui_icon_joystick"); p.Word("Pick"); p.Icon("ui_icon_skill_button"); p.Word("Lock in"); });
        BuildBar(screen, "HintBar_P2", false, 330f, 70f, 26f,
            p => { p.Badge("2", Sky); p.Icon("ui_icon_arrow_left"); p.Icon("ui_icon_arrow_right"); p.Word("Pick"); p.Key("R Shift"); p.Word("Lock in"); },
            p => { p.Badge("2", Sky); p.Icon("ui_icon_joystick"); p.Word("Pick"); p.Icon("ui_icon_skill_button"); p.Word("Lock in"); });
        return true;
    }

    // Perbaikan untuk hint yang sudah dibuat: ikon putih di atas keycap krem tidak terlihat, jadi diwarnai gelap.
    static bool FixIconColors(Transform root)
    {
        bool changed = false;
        foreach (var img in root.GetComponentsInChildren<Image>(true))
        {
            if (img.name != "Icon" || img.transform.parent == null || !img.transform.parent.name.StartsWith("Icon_")) continue;
            if (img.color == Ink) continue;
            img.color = Ink;
            changed = true;
        }
        return changed;
    }

    // Hint lama (teks statis, pil controller sementara, komponen penggantinya) dimatikan atau dibuang.
    static void RetireOldHints(Transform screen)
    {
        var oldHome = screen.GetComponent<DeviceHint>();
        if (oldHome != null) Object.DestroyImmediate(oldHome);
        Transform ctrl = screen.Find("Hint_Controller");
        if (ctrl != null) Object.DestroyImmediate(ctrl.gameObject);

        foreach (Transform c in screen)
        {
            if (c.name != "Hint" || c.GetComponent<TMP_Text>() == null) continue;
            var dht = c.GetComponent<DeviceHintText>();
            if (dht != null) Object.DestroyImmediate(dht);
            c.gameObject.SetActive(false);
        }
    }

    static void BuildBar(Transform screen, string name, bool playerA, float x, float y, float textSize,
                         System.Action<Pill> keyboard, System.Action<Pill> controller)
    {
        var bar = NewRect(name, screen);
        bar.anchorMin = bar.anchorMax = new Vector2(0.5f, 0f);
        bar.pivot = new Vector2(0.5f, 0.5f);
        bar.sizeDelta = new Vector2(1000f, 90f);
        bar.anchoredPosition = new Vector2(x, y);

        var kb = new Pill(bar, "Keyboard", textSize);
        keyboard(kb);
        var ctrl = new Pill(bar, "Controller", textSize);
        controller(ctrl);

        var dh = bar.gameObject.AddComponent<DeviceHint>();
        var so = new SerializedObject(dh);
        so.FindProperty("keyboardHint").objectReferenceValue = kb.Root.gameObject;
        so.FindProperty("controllerHint").objectReferenceValue = ctrl.Root.gameObject;
        so.FindProperty("playerA").boolValue = playerA;
        so.ApplyModifiedPropertiesWithoutUndo();
        ctrl.Root.gameObject.SetActive(false);
    }

    // Satu pil hint: latar krem berbingkai, isinya baris keycap dan kata.
    class Pill
    {
        public readonly RectTransform Root;
        readonly float _size;

        public Pill(Transform parent, string name, float textSize)
        {
            _size = textSize;
            Root = NewRect(name, parent);
            Root.anchorMin = Root.anchorMax = Root.pivot = new Vector2(0.5f, 0.5f);
            Root.anchoredPosition = Vector2.zero;

            var bg = Root.gameObject.AddComponent<Image>();
            bg.sprite = Load("ui_badge");
            bg.type = bg.sprite != null ? Image.Type.Sliced : Image.Type.Simple;
            bg.color = Cream;
            bg.raycastTarget = false;

            var hlg = Root.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 12f;
            hlg.padding = new RectOffset(30, 30, 10, 10);
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = hlg.childControlHeight = true;
            hlg.childForceExpandWidth = hlg.childForceExpandHeight = false;

            var fit = Root.gameObject.AddComponent<ContentSizeFitter>();
            fit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        }

        public void Key(string label)
        {
            var cap = KeyBase("Key_" + label);
            var t = Text("Label", cap, label, _size - 2f, Ink);
            float w = t.GetPreferredValues(label, 1000f, 100f).x;
            cap.GetComponent<LayoutElement>().preferredWidth = Mathf.Max(56f, w + 28f);
            Stretch(t.rectTransform, 4f);
        }

        public void Icon(string sprite)
        {
            var cap = KeyBase("Icon_" + sprite);
            cap.GetComponent<LayoutElement>().preferredWidth = 58f;
            var icon = NewRect("Icon", cap);
            icon.anchorMin = icon.anchorMax = icon.pivot = new Vector2(0.5f, 0.5f);
            icon.sizeDelta = new Vector2(34f, 34f);
            var img = icon.gameObject.AddComponent<Image>();
            img.sprite = Load(sprite);
            img.color = Ink;   // PNG ikon berwarna putih (topeng), harus diwarnai agar terlihat di atas keycap krem
            img.preserveAspect = true;
            img.raycastTarget = false;
        }

        public void Word(string text) => Text("Word", Root, text, _size, Ink);

        public void Sep()
        {
            var t = Text("Sep", Root, "|", _size, InkSoft);
            t.fontStyle = FontStyles.Normal;
        }

        public void Badge(string number, Color color)
        {
            var b = NewRect("Badge_" + number, Root);
            var img = b.gameObject.AddComponent<Image>();
            img.sprite = Load("ui_badge");
            img.type = img.sprite != null ? Image.Type.Sliced : Image.Type.Simple;
            img.color = color;
            img.raycastTarget = false;
            var le = b.gameObject.AddComponent<LayoutElement>();
            le.preferredWidth = 46f;
            le.preferredHeight = 46f;
            var t = Text("Number", b, number, _size, Ink);
            Stretch(t.rectTransform, 0f);
        }

        RectTransform KeyBase(string name)
        {
            var cap = NewRect(name, Root);
            var img = cap.gameObject.AddComponent<Image>();
            img.sprite = Load("ui_keycap");
            img.type = img.sprite != null ? Image.Type.Sliced : Image.Type.Simple;
            img.raycastTarget = false;
            var le = cap.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = 56f;
            return cap;
        }
    }

    // ================================================================
    // Gambar hint lama di scene
    // ================================================================

    // Hint lama Matin adalah gambar yang ditambahkan langsung di scene: "Hint" di Home dan "Hint Image" di Cat Select.
    // Keduanya digantikan hint UI baru, jadi dihapus dari scene yang sedang terbuka (simpan scene dengan Ctrl+S).
    static void RemoveSceneBitmapHints()
    {
        var flow = Object.FindObjectOfType<MainMenuFlow>(true);
        if (flow == null)
        {
            Debug.LogWarning("Scene MainMenu tidak sedang terbuka. Hapus manual objek gambar \"Hint\" (di Screen_Home) dan \"Hint Image\" " +
                             "(di Cat Select) di scene MainMenu agar tidak dobel dengan hint baru.");
            return;
        }

        var doomed = new List<GameObject>();
        foreach (var t in flow.GetComponentsInChildren<Transform>(true))
        {
            bool bitmapHint = t.name == "Hint Image" ||
                              (t.name == "Hint" && t.GetComponent<Image>() != null && t.GetComponent<TMP_Text>() == null);
            if (!bitmapHint) continue;
            // Bagian asli prefab tidak bisa dihapus dari instance; hanya objek yang ditambahkan di scene.
            if (PrefabUtility.IsPartOfPrefabInstance(t.gameObject) && !PrefabUtility.IsAddedGameObjectOverride(t.gameObject)) continue;
            doomed.Add(t.gameObject);
        }

        foreach (var go in doomed) Undo.DestroyObjectImmediate(go);
        if (doomed.Count > 0)
        {
            EditorSceneManager.MarkSceneDirty(flow.gameObject.scene);
            Debug.Log("Dihapus dari scene: " + doomed.Count + " gambar hint lama. Tekan Ctrl+S untuk menyimpan scene.");
        }
        else Debug.Log("Tidak ada gambar hint lama di scene yang terbuka.");
    }

    // ================================================================
    // Pembantu
    // ================================================================

    static RectTransform NewRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    static TMP_Text Text(string name, Transform parent, string text, float size, Color color)
    {
        var rt = NewRect(name, parent);
        var tmp = rt.gameObject.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = size;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = color;
        tmp.raycastTarget = false;
        tmp.enableWordWrapping = false;
        UIFonts.ApplyBody(tmp);
        return tmp;
    }

    static void Stretch(RectTransform rt, float bottomShift)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(0f, bottomShift);
        rt.offsetMax = Vector2.zero;
    }

    static Sprite Load(string name) => AssetDatabase.LoadAssetAtPath<Sprite>(SpriteDir + name + ".png");
}
