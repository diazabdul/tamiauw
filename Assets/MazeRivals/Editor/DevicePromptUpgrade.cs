using UnityEditor;
using UnityEngine;

// Menambah lencana controller (hijau OK / merah BACK) + DeviceHint ke prompt yang SUDAH ada di prefab,
// tanpa membangun ulang atau menimpa editan: Match Over ("Prompt R" / "Prompt Esc") dan Pause ("KeyHint").
// Idempoten: grup yang sudah punya DeviceHint dilewati.
public static class DevicePromptUpgrade
{
    [MenuItem("Tools/MazeRivals/UI/Tambah Petunjuk Controller (Hijau-Merah)", false, 84)]
    static void Run()
    {
        int prefabs = 0, groups = 0;
        foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/MazeRivals" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                int n = 0;
                foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                {
                    ControllerBadge.Kind kind;
                    if (t.name == "Prompt R") kind = ControllerBadge.Kind.Confirm;
                    else if (t.name == "Prompt Esc" || t.name == "KeyHint") kind = ControllerBadge.Kind.Back;
                    else continue;
                    if (t.GetComponent<DeviceHint>() != null) continue;
                    Transform cap = t.Find("Keycap");
                    if (cap == null) continue;
                    ControllerBadge badge = ControllerBadge.Create(t, kind);
                    badge.transform.SetSiblingIndex(cap.GetSiblingIndex() + 1);
                    var hint = t.gameObject.AddComponent<DeviceHint>();
                    var so = new SerializedObject(hint);
                    so.FindProperty("keyboardHint").objectReferenceValue = cap.gameObject;
                    so.FindProperty("controllerHint").objectReferenceValue = badge.gameObject;
                    so.ApplyModifiedPropertiesWithoutUndo();
                    n++;
                }
                if (n > 0) { PrefabUtility.SaveAsPrefabAsset(root, path); prefabs++; groups += n; }
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
        AssetDatabase.SaveAssets();
        Debug.Log("Petunjuk controller: " + groups + " prompt ditambah di " + prefabs + " prefab. (Commit prefab yang berubah.)");
    }
}
