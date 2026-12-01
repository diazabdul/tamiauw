using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Mengubah semua Canvas Scaler (mode Scale With Screen Size) di prefab dan scene proyek ke Screen Match Mode = Expand.
// Dengan Expand, area referensi 1920x1080 selalu muat penuh di layar mana pun (16:10, 21:9, 4:3), jadi UI tidak terpotong.
// Aman dijalankan berulang: yang sudah Expand tidak disentuh dan tata letak lain tidak diubah.
public static class CanvasExpandTool
{
    [MenuItem("Tools/Maze Rivals/Terapkan Canvas Expand (semua prefab dan scene)", priority = 83)]
    public static void Apply()
    {
        int prefabs = 0, scalers = 0, scenes = 0;

        foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/MazeRivals" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                int n = Fix(root);
                if (n > 0) { PrefabUtility.SaveAsPrefabAsset(root, path); prefabs++; scalers += n; }
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            SceneSetup[] previous = EditorSceneManager.GetSceneManagerSetup();
            foreach (string guid in AssetDatabase.FindAssets("t:Scene", new[] { "Assets/MazeRivals", "Assets/Scenes" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                Scene sc = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                int n = 0;
                foreach (GameObject r in sc.GetRootGameObjects()) n += Fix(r);
                if (n > 0) { EditorSceneManager.MarkSceneDirty(sc); EditorSceneManager.SaveScene(sc); scenes++; scalers += n; }
            }
            if (previous != null && previous.Length > 0) EditorSceneManager.RestoreSceneManagerSetup(previous);
        }
        else Debug.Log("Scene dilewati (perubahan scene belum disimpan). Prefab sudah diproses.");

        AssetDatabase.SaveAssets();
        Debug.Log("Canvas Expand: " + scalers + " Canvas Scaler diubah (" + prefabs + " prefab, " + scenes + " scene).");
    }

    static int Fix(GameObject root)
    {
        int n = 0;
        var list = new List<CanvasScaler>();
        root.GetComponentsInChildren(true, list);
        foreach (CanvasScaler s in list)
        {
            if (s.uiScaleMode != CanvasScaler.ScaleMode.ScaleWithScreenSize) continue;
            if (s.screenMatchMode == CanvasScaler.ScreenMatchMode.Expand) continue;
            s.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            EditorUtility.SetDirty(s);
            n++;
        }
        return n;
    }
}
