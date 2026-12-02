using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

// Menambahkan ajakan "Press [tombol] when ready" per pemain dan stempel READY! ke layar Get Ready/Swap Roles
// di GameUI_Canvas.prefab, menggantikan ajakan tunggal "Press Space to continue". Aman dijalankan berulang.
public static partial class HudBuilder
{
    static readonly Color ReadyGreen = new Color32(0x2E, 0xD8, 0xA3, 0xFF);

    [MenuItem("Tools/Maze Rivals/Tambah Siap Per Pemain ke Layar Get Ready", priority = 77)]
    static void UpgradeReadyScreen()
    {
        string path = SceneBuilderBootstrapper.GameUIPrefabPath;
        if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null) { Debug.LogWarning("GameUI_Canvas.prefab tidak ditemukan."); return; }
        if (UIFonts.Body == null || UIFonts.Display == null) { Debug.LogWarning("Font TMP tidak ditemukan di Assets/Font/."); return; }

        _missingSprites = 0;
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            Transform panel = root.transform.Find("SwapPanel");
            var ui = panel != null ? panel.GetComponent<SwapScreenUI>() : null;
            if (ui == null) { Debug.LogWarning("SwapPanel/SwapScreenUI tidak ditemukan. Jalankan Build Round Screens from Figma dulu."); return; }

            var so = new SerializedObject(ui);
            if (so.FindProperty("promptA").objectReferenceValue != null) { Debug.Log("Layar Get Ready sudah punya tombol siap per pemain."); return; }

            Transform old = panel.Find("ContinuePrompt");
            if (old != null) Object.DestroyImmediate(old.gameObject);

            BuildReadyPrompt(panel, so, true, 480f);
            BuildReadyPrompt(panel, so, false, 1440f);
            BuildReadyStamp(panel, so, true, 660f);
            BuildReadyStamp(panel, so, false, 1620f);

            so.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, path);
            Debug.Log("Layar Get Ready: tombol siap per pemain ditambahkan." + (_missingSprites > 0 ? " PERINGATAN: " + _missingSprites + " sprite tidak ditemukan." : ""));
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
        AssetDatabase.SaveAssets();
    }

    static void BuildReadyPrompt(Transform panel, SerializedObject so, bool isA, float x)
    {
        string s = isA ? "A" : "B";
        RectTransform prompt = NewRT("ReadyPrompt" + s, panel);
        Anchor(prompt, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0.5f, 0f), new Vector2(560f, 61f), new Vector2(x, 21f));
        HLG(prompt, 14f, TextAnchor.MiddleCenter);
        Fit(prompt, true, true);
        NewText("Press", prompt, "Press", 34, Color.white, TextAlignmentOptions.Left);
        Keycap cap = BuildKeycap(prompt, isA ? "Q" : "R Shift", hPad: 36).GetComponent<Keycap>();
        NewText("WhenReady", prompt, "when ready", 34, Color.white, TextAlignmentOptions.Left);

        so.FindProperty("prompt" + s).objectReferenceValue = prompt.gameObject;
        so.FindProperty("key" + s).objectReferenceValue = cap;
    }

    static void BuildReadyStamp(Transform panel, SerializedObject so, bool isA, float x)
    {
        string s = isA ? "A" : "B";
        RectTransform stamp = NewRT("ReadyStamp" + s, panel);
        Anchor(stamp, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0.5f, 0.5f), new Vector2(300f, 100f), new Vector2(x, -430f));
        Image bg = NewImage("Bg", stamp, "ui_badge", ReadyGreen, true, stretch: true);
        TextMeshProUGUI label = NewText("Label", stamp, "READY!", 60, Ink, TextAlignmentOptions.Center, display: true);
        Stretch(label.rectTransform);
        stamp.gameObject.SetActive(false);

        so.FindProperty("stamp" + s).objectReferenceValue = stamp;
    }
}
