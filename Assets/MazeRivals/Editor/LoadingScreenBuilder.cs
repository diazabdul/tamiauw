using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

// Membuat prefab layar loading (Resources/UI/LoadingScreen.prefab) bergaya Mint & Krem. Setelah ada, prefab tidak
// ditimpa: edit tampilannya langsung di Unity. Menu "Buat Ulang" menimpanya dari awal.
public static class LoadingScreenBuilder
{
    const string Dir = "Assets/MazeRivals/Resources/UI";
    const string PrefabPath = Dir + "/LoadingScreen.prefab";
    const string RoundPath = Dir + "/ui_round.png";
    const string FxDir = "Assets/MazeRivals/Art/MenuFX";
    const string BadgePath = "Assets/2D/tamiauw-ui-png-v1/1x/ui_badge.png";

    static readonly Color Ink = new Color32(43, 30, 63, 255);
    static readonly Color InkSoft = new Color32(111, 95, 134, 255);
    static readonly Color Cream = new Color32(255, 246, 229, 255);
    static readonly Color Orange = new Color32(255, 138, 31, 255);
    static readonly Color Track = new Color32(244, 240, 250, 255);

    [MenuItem("Tools/Maze Rivals/Buat Prefab Loading Screen", priority = 74)]
    public static void Build()
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) != null)
        {
            Debug.Log("Prefab Loading Screen sudah ada. Edit langsung di Unity, atau pakai menu 'Buat Ulang Prefab Loading Screen' untuk membuat dari awal.");
            return;
        }
        BuildPrefab();
    }

    [MenuItem("Tools/Maze Rivals/Buat Ulang Prefab Loading Screen (menimpa edit manual)", priority = 75)]
    public static void Rebuild() => BuildPrefab();

    static void BuildPrefab()
    {
        var round = AssetDatabase.LoadAssetAtPath<Sprite>(RoundPath);
        var badge = AssetDatabase.LoadAssetAtPath<Sprite>(BadgePath);
        var gradient = AssetDatabase.LoadAssetAtPath<Sprite>(FxDir + "/menu_bg_gradient.png");
        var checker = AssetDatabase.LoadAssetAtPath<Texture2D>(FxDir + "/menu_bg_checker.png");
        var titleMat = AssetDatabase.LoadAssetAtPath<Material>(FxDir + "/Title_Outline.mat");
        if (round == null) Debug.LogWarning("ui_round.png tidak ditemukan; jalankan 'Buat Prefab Overlay' dulu. Bar akan persegi.");

        var root = new GameObject("LoadingScreen", typeof(RectTransform));
        var canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 300;
        var scaler = root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;   // 1920x1080 selalu muat penuh (16:10, 21:9, dll tidak terpotong)
        root.AddComponent<GraphicRaycaster>();
        var group = root.AddComponent<CanvasGroup>();
        var ui = root.AddComponent<LoadingScreenUI>();

        // --- latar ---
        var bg = Stretch("Background", root.transform);
        var bgImg = bg.gameObject.AddComponent<Image>();
        bgImg.sprite = gradient;
        bgImg.color = gradient != null ? Color.white : new Color32(255, 170, 120, 255);
        if (checker != null)
        {
            var ck = Stretch("Checker", root.transform);
            var raw = ck.gameObject.AddComponent<RawImage>();
            raw.texture = checker;
            raw.uvRect = new Rect(0f, 0f, 1920f / 256f, 1080f / 256f);
            raw.raycastTarget = false;
            ck.gameObject.AddComponent<MenuBackdropFX>();
        }

        // --- judul + chip ---
        var title = Text("Title", root.transform, "Level 1", 150, Cream, new Vector2(1500f, 190f), new Vector2(0f, 300f), true);
        if (titleMat != null) title.fontSharedMaterial = titleMat;

        var pill = Rect("InfoPill", root.transform, new Vector2(620f, 72f), new Vector2(0f, 175f));
        var pillImg = pill.gameObject.AddComponent<Image>();
        pillImg.sprite = badge;
        pillImg.type = badge != null ? Image.Type.Sliced : Image.Type.Simple;
        pillImg.color = Cream;
        pillImg.raycastTarget = false;
        var info = Text("Info", pill, "EASY  |  NO SKILLS", 34, Ink, new Vector2(620f, 72f), Vector2.zero, false);

        // --- bar ---
        var trackOuter = Rect("Track", root.transform, new Vector2(1200f, 50f), new Vector2(0f, -70f));
        Round(trackOuter.gameObject.AddComponent<Image>(), round, Ink);
        var trackBg = Rect("TrackBg", trackOuter, new Vector2(1188f, 38f), Vector2.zero);
        Round(trackBg.gameObject.AddComponent<Image>(), round, Track);
        var fill = Rect("Fill", trackBg, Vector2.zero, Vector2.zero);
        fill.anchorMin = Vector2.zero; fill.anchorMax = new Vector2(0f, 1f);
        fill.offsetMin = fill.offsetMax = Vector2.zero;
        Round(fill.gameObject.AddComponent<Image>(), round, Orange);

        var runnerA = Runner("RunnerA", trackBg, 140f);
        var runnerB = Runner("RunnerB", trackBg, 120f);

        // --- kartu tips ---
        var card = Rect("TipCard", root.transform, new Vector2(1320f, 150f), new Vector2(0f, -300f));
        Round(card.gameObject.AddComponent<Image>(), round, Ink);
        var cardIn = Rect("Inner", card, new Vector2(1308f, 138f), Vector2.zero);
        Round(cardIn.gameObject.AddComponent<Image>(), round, Cream);
        var tag = Rect("TipTag", cardIn, new Vector2(120f, 48f), new Vector2(-540f, 0f));
        Round(tag.gameObject.AddComponent<Image>(), round, Orange);
        Text("TipLabel", tag, "TIP", 30, Ink, new Vector2(120f, 48f), Vector2.zero, false);
        var tip = Text("TipText", cardIn, "", 36, Ink, new Vector2(1060f, 110f), new Vector2(70f, 0f), false);

        // --- sambungkan ---
        var so = new SerializedObject(ui);
        so.FindProperty("group").objectReferenceValue = group;
        so.FindProperty("track").objectReferenceValue = trackBg;
        so.FindProperty("fill").objectReferenceValue = fill;
        so.FindProperty("runnerA").objectReferenceValue = runnerA;
        so.FindProperty("runnerB").objectReferenceValue = runnerB;
        so.FindProperty("runnerAImage").objectReferenceValue = runnerA.GetComponent<Image>();
        so.FindProperty("runnerBImage").objectReferenceValue = runnerB.GetComponent<Image>();
        so.FindProperty("title").objectReferenceValue = title;
        so.FindProperty("info").objectReferenceValue = info;
        so.FindProperty("tipText").objectReferenceValue = tip;
        so.FindProperty("tipCard").objectReferenceValue = card;
        so.ApplyModifiedPropertiesWithoutUndo();

        if (!AssetDatabase.IsValidFolder(Dir)) { Debug.LogWarning("Folder " + Dir + " tidak ada."); Object.DestroyImmediate(root); return; }
        PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        Object.DestroyImmediate(root);
        AssetDatabase.SaveAssets();
        Debug.Log("Prefab Loading Screen dibuat: " + PrefabPath);
    }

    // ---------- pembantu ----------

    static RectTransform Rect(string name, Transform parent, Vector2 size, Vector2 pos)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = size;
        rt.anchoredPosition = pos;
        return rt;
    }

    static RectTransform Stretch(string name, Transform parent)
    {
        var rt = Rect(name, parent, Vector2.zero, Vector2.zero);
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        return rt;
    }

    static void Round(Image img, Sprite round, Color color)
    {
        img.sprite = round;
        img.type = round != null ? Image.Type.Sliced : Image.Type.Simple;
        img.color = color;
        img.raycastTarget = false;
    }

    static TMP_Text Text(string name, Transform parent, string text, float size, Color color, Vector2 box, Vector2 pos, bool display)
    {
        var rt = Rect(name, parent, box, pos);
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        t.text = text;
        t.fontSize = size;
        t.color = color;
        t.alignment = TextAlignmentOptions.Center;
        t.raycastTarget = false;
        t.enableWordWrapping = true;
        if (display) UIFonts.ApplyDisplay(t); else { UIFonts.ApplyBody(t); t.fontStyle = FontStyles.Bold; }
        return t;
    }

    // Kucing pelari: berdiri di tepi atas bar (anchor atas, pivot bawah).
    static RectTransform Runner(string name, Transform parent, float size)
    {
        var rt = Rect(name, parent, new Vector2(size, size), Vector2.zero);
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0.5f, 0f);
        var img = rt.gameObject.AddComponent<Image>();
        img.preserveAspect = true;
        img.raycastTarget = false;
        return rt;
    }
}
