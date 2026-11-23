using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

// Menambahkan baris "Reset tutorial (DEV)" ke prefab Settings yang sudah ada (tanpa menimpa edit manual).
// Aman dijalankan berulang.
public static class SettingsTutorialResetBuilder
{
    const string RowName = "Row_Reset tutorial (DEV)";

    [MenuItem("Tools/Maze Rivals/Tambah Tombol Reset Tutorial ke Settings", priority = 76)]
    public static void Run()
    {
        string path = OverlayPrefabBuilder.SettingsPath;
        if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null) { Debug.LogWarning("Prefab Settings tidak ditemukan: " + path); return; }
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var settings = root.GetComponent<SettingsOverlay>();
            var panel = root.transform.Find("Panel") as RectTransform;
            if (settings == null || panel == null) { Debug.LogWarning("Struktur prefab Settings tidak dikenali."); return; }
            if (panel.Find(RowName) != null) { Debug.Log("Tombol Reset Tutorial sudah ada."); return; }

            var reset = panel.Find("Row_Reset to default") as RectTransform;
            var back = panel.Find("Row_Back") as RectTransform;
            if (reset == null || back == null) { Debug.LogWarning("Baris Reset/Back tidak ditemukan di prefab Settings."); return; }

            const float grow = 70f, step = 65f;
            panel.sizeDelta += new Vector2(0f, grow);
            // Semua isi naik setengah penambahan tinggi; Back dan Hint turun sebesar satu baris baru.
            foreach (RectTransform c in panel)
            {
                float dy = grow * 0.5f;
                if (c == back || c.name == "Hint") dy -= step;
                c.anchoredPosition += new Vector2(0f, dy);
            }

            var row = Object.Instantiate(reset.gameObject, panel).GetComponent<RectTransform>();
            row.name = RowName;
            row.anchoredPosition = reset.anchoredPosition - new Vector2(0f, step);
            row.SetSiblingIndex(back.GetSiblingIndex());
            var label = row.GetComponentInChildren<TMP_Text>(true);
            if (label != null) label.text = "RESET TUTORIAL (DEV)";
            var btn = row.transform.childCount > 0 ? row.transform.GetChild(0).GetComponent<Image>() : null;
            if (btn != null) btn.color = UiKit.Gold;

            var so = new SerializedObject(settings);
            var arr = so.FindProperty("rows");
            int at = -1;
            for (int i = 0; i < arr.arraySize; i++)
                if (arr.GetArrayElementAtIndex(i).FindPropertyRelative("field").enumValueIndex == (int)SettingsOverlay.Field.Back) at = i;
            if (at < 0) at = arr.arraySize;
            arr.InsertArrayElementAtIndex(at);
            var e = arr.GetArrayElementAtIndex(at);
            e.FindPropertyRelative("field").enumValueIndex = (int)SettingsOverlay.Field.ResetTutorial;
            e.FindPropertyRelative("highlight").objectReferenceValue = row.GetComponent<Image>();
            foreach (var f in new[] { "valueText", "fill", "handle", "toggle", "knob" })
                e.FindPropertyRelative(f).objectReferenceValue = null;
            so.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, path);
            Debug.Log("Tombol Reset Tutorial (DEV) ditambahkan ke prefab Settings.");
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }
}
