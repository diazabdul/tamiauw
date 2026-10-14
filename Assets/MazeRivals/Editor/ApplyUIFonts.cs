using TMPro;
using UnityEditor;
using UnityEngine;

// Memasang font Figma ke prefab UI yang sudah ada. Hanya teks yang masih memakai font bawaan TMP
// (atau kosong) yang diganti; teks yang fontnya sudah kamu pilih sendiri tidak disentuh.
public static class ApplyUIFonts
{
    static readonly string[] PrefabPaths =
    {
        "Assets/MazeRivals/Prefabs/MainMenu_Canvas.prefab",
        "Assets/MazeRivals/Prefabs/GameUI_Canvas.prefab",
        "Assets/MazeRivals/Prefabs/GameFeedbacks.prefab",
    };

    [MenuItem("Tools/Maze Rivals/Apply UI Fonts", priority = 71)]
    static void Apply()
    {
        TMP_FontAsset display = UIFonts.Display;
        TMP_FontAsset body = UIFonts.Body;
        if (display == null || body == null)
        {
            EditorUtility.DisplayDialog("Font tidak ditemukan",
                "Pastikan " + UIFonts.DisplayPath + " dan " + UIFonts.BodyPath + " ada.", "OK");
            return;
        }

        TMP_FontAsset oldDefault = TMP_Settings.defaultFontAsset;
        int changed = 0;

        foreach (string path in PrefabPaths)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null) continue;

            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                int inPrefab = 0;
                foreach (TMP_Text text in root.GetComponentsInChildren<TMP_Text>(true))
                {
                    bool isDefault = text.font == null || text.font == oldDefault;
                    if (!isDefault) continue;

                    text.font = UIFonts.IsDisplayText(text) ? display : body;
                    inPrefab++;
                }

                if (inPrefab > 0)
                {
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                    changed += inPrefab;
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        SetProjectDefault(body);
        AssetDatabase.SaveAssets();
        Debug.Log("Apply UI Fonts: " + changed + " teks diperbarui. Font default TMP sekarang " + body.name + ".");
    }

    // Teks TMP baru yang kamu buat di editor ikut memakai font body.
    static void SetProjectDefault(TMP_FontAsset font)
    {
        TMP_Settings settings = TMP_Settings.instance;
        if (settings == null) return;

        var so = new SerializedObject(settings);
        SerializedProperty prop = so.FindProperty("m_defaultFontAsset");
        if (prop == null) return;

        prop.objectReferenceValue = font;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(settings);
    }
}
