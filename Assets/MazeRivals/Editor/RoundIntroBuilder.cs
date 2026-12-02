using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

// Membuat prefab Resources/UI/RoundIntro (hitung mundur + banner level) sekali. Tidak menimpa prefab yang sudah ada.
public static class RoundIntroBuilder
{
    const string PrefabPath = "Assets/MazeRivals/Resources/UI/RoundIntro.prefab";
    const string FxDir = "Assets/MazeRivals/Art/MenuFX";

    [MenuItem("Tools/Maze Rivals/Buat Prefab Intro Ronde (Hitung Mundur)", priority = 78)]
    public static void Build()
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) != null)
        {
            Debug.Log("Prefab Intro Ronde sudah ada. Edit langsung di Unity: " + PrefabPath);
            return;
        }
        var titleMat = AssetDatabase.LoadAssetAtPath<Material>(FxDir + "/Title_Outline.mat");

        var root = new GameObject("RoundIntro", typeof(RectTransform));
        var canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 500;
        var scaler = root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;   // 1920x1080 selalu muat penuh (16:10, 21:9, dll tidak terpotong)
        var ui = root.AddComponent<RoundIntroUI>();

        // Angka hitung mundur. Warna diganti per angka oleh kode (mint, mint, emas, emas untuk GO).
        var count = Text("Count", root.transform, "3", 380, new Color(0.55f, 0.82f, 0.70f), new Vector2(1200f, 600f), Vector2.zero, titleMat);

        var banner = Rect("Banner", root.transform, new Vector2(1400f, 260f), new Vector2(0f, 120f));
        var group = banner.gameObject.AddComponent<CanvasGroup>();
        group.interactable = false;
        group.blocksRaycasts = false;
        group.alpha = 0f;
        var title = Text("Title", banner, "LEVEL 1", 150, UiKit.Cream, new Vector2(1400f, 180f), new Vector2(0f, 50f), titleMat);
        var sub = Text("Sub", banner, "EASY  |  NO SKILLS", 64, new Color(0.55f, 0.82f, 0.70f), new Vector2(1400f, 100f), new Vector2(0f, -70f), titleMat);
        count.gameObject.SetActive(false);

        var so = new SerializedObject(ui);
        so.FindProperty("count").objectReferenceValue = count;
        so.FindProperty("banner").objectReferenceValue = banner;
        so.FindProperty("bannerGroup").objectReferenceValue = group;
        so.FindProperty("title").objectReferenceValue = title;
        so.FindProperty("sub").objectReferenceValue = sub;
        so.ApplyModifiedPropertiesWithoutUndo();

        if (!AssetDatabase.IsValidFolder("Assets/MazeRivals/Resources/UI")) { Debug.LogWarning("Folder Resources/UI tidak ada."); Object.DestroyImmediate(root); return; }
        PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        Object.DestroyImmediate(root);
        AssetDatabase.SaveAssets();
        Debug.Log("Prefab Intro Ronde dibuat: " + PrefabPath + ". Edit font, ukuran, dan material langsung di prefab.");
    }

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

    static TMP_Text Text(string name, Transform parent, string text, float size, Color color, Vector2 box, Vector2 pos, Material mat)
    {
        var rt = Rect(name, parent, box, pos);
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        t.text = text;
        t.fontSize = size;
        t.color = color;
        t.alignment = TextAlignmentOptions.Center;
        t.raycastTarget = false;
        t.enableWordWrapping = false;
        UIFonts.ApplyDisplay(t);
        if (mat != null) t.fontSharedMaterial = mat;
        else { t.outlineWidth = 0.28f; t.outlineColor = new Color32(51, 43, 61, 255); }
        return t;
    }
}
