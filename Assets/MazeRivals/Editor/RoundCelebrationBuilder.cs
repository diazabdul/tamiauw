using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

// Membuat prefab Resources/UI/RoundCelebration (banner selebrasi) sekali. Tidak menimpa prefab yang sudah ada.
public static class RoundCelebrationBuilder
{
    const string PrefabPath = "Assets/MazeRivals/Resources/UI/RoundCelebration.prefab";
    const string FxDir = "Assets/MazeRivals/Art/MenuFX";

    [MenuItem("Tools/Maze Rivals/Buat Prefab Selebrasi Ronde", priority = 80)]
    public static void Build()
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) != null)
        {
            Debug.Log("Prefab Selebrasi Ronde sudah ada. Edit langsung di Unity: " + PrefabPath);
            return;
        }
        if (!AssetDatabase.IsValidFolder("Assets/MazeRivals/Resources/UI")) { Debug.LogWarning("Folder Resources/UI tidak ada."); return; }
        var titleMat = AssetDatabase.LoadAssetAtPath<Material>(FxDir + "/Title_Outline.mat");

        var root = new GameObject("RoundCelebration", typeof(RectTransform));
        var canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 480;
        var scaler = root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        var ui = root.AddComponent<RoundCelebrationUI>();

        var banner = Rect("Banner", root.transform, new Vector2(1920f, 300f), new Vector2(0f, 330f));
        var group = banner.gameObject.AddComponent<CanvasGroup>();
        group.interactable = false;
        group.blocksRaycasts = false;
        group.alpha = 0f;

        var band = Rect("Band", banner, new Vector2(1920f, 300f), Vector2.zero);
        var bandImg = band.gameObject.AddComponent<Image>();
        bandImg.color = new Color(UiKit.Night.r, UiKit.Night.g, UiKit.Night.b, 0.6f);
        bandImg.raycastTarget = false;

        var headline = Text("Headline", banner, "BALL WINS THE ROUND!", 120, UiKit.Cream, new Vector2(1800f, 150f), new Vector2(0f, 45f), titleMat);
        var sub = Text("Sub", banner, "Player", 64, UiKit.Gold, new Vector2(1800f, 90f), new Vector2(0f, -75f), titleMat);

        var so = new SerializedObject(ui);
        so.FindProperty("banner").objectReferenceValue = banner;
        so.FindProperty("group").objectReferenceValue = group;
        so.FindProperty("headline").objectReferenceValue = headline;
        so.FindProperty("sub").objectReferenceValue = sub;
        so.ApplyModifiedPropertiesWithoutUndo();

        PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        Object.DestroyImmediate(root);
        AssetDatabase.SaveAssets();
        Debug.Log("Prefab Selebrasi Ronde dibuat: " + PrefabPath + ". Edit font, warna band, dan ukuran langsung di prefab.");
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
