using UnityEditor;
using UnityEngine;

// Membuat prefab Resources/FX/FinishFish dari model Assets/Mesh/Ikan.fbx (material toon ikan dipasang otomatis).
// Dipakai FinishFlag: ikan melayang dan berputar di atas keset finish. Tidak menimpa prefab yang sudah ada.
public static class FinishFishBuilder
{
    const string ModelPath = "Assets/Mesh/Ikan.fbx";
    const string Dir = "Assets/MazeRivals/Resources/FX";
    const string PrefabPath = Dir + "/FinishFish.prefab";

    [MenuItem("Tools/Maze Rivals/Buat Prefab Ikan Finish", priority = 82)]
    public static void Build()
    {
        var existing = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        if (existing != null)
        {
            // Prefab sudah ada: hanya tambahkan komponen putar bila belum ada (edit manual tetap utuh).
            var contents = PrefabUtility.LoadPrefabContents(PrefabPath);
            if (contents.GetComponent<FinishFishSpinner>() == null)
            {
                contents.AddComponent<FinishFishSpinner>();
                PrefabUtility.SaveAsPrefabAsset(contents, PrefabPath);
                Debug.Log("FinishFishSpinner ditambahkan ke prefab Ikan Finish. Atur kecepatan putar, tinggi, dan ukuran langsung di prefab.");
            }
            else Debug.Log("Prefab Ikan Finish sudah lengkap. Edit langsung di Unity: " + PrefabPath);
            PrefabUtility.UnloadPrefabContents(contents);
            return;
        }
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
        if (model == null) { Debug.LogWarning("Model tidak ditemukan: " + ModelPath); return; }

        if (!AssetDatabase.IsValidFolder("Assets/MazeRivals/Resources")) AssetDatabase.CreateFolder("Assets/MazeRivals", "Resources");
        if (!AssetDatabase.IsValidFolder(Dir)) AssetDatabase.CreateFolder("Assets/MazeRivals/Resources", "FX");

        var inst = (GameObject)PrefabUtility.InstantiatePrefab(model);
        PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        inst.name = "FinishFish";
        inst.transform.position = Vector3.zero;
        inst.transform.rotation = Quaternion.identity;

        // Ganti tiap material bawaan FBX dengan versi Toon yang namanya cocok (Toon_<nama>_*), kalau ada.
        int swapped = 0;
        foreach (var r in inst.GetComponentsInChildren<Renderer>())
        {
            var mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
            {
                if (mats[i] == null) continue;
                string n = mats[i].name;
                foreach (var guid in AssetDatabase.FindAssets("Toon_" + n + " t:Material"))
                {
                    var toon = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
                    if (toon != null && toon.name.StartsWith("Toon_" + n)) { mats[i] = toon; swapped++; break; }
                }
            }
            r.sharedMaterials = mats;
        }

        inst.AddComponent<FinishFishSpinner>();
        PrefabUtility.SaveAsPrefabAsset(inst, PrefabPath);
        Object.DestroyImmediate(inst);
        AssetDatabase.SaveAssets();
        Debug.Log("Prefab Ikan Finish dibuat: " + PrefabPath + " (material toon terpasang: " + swapped + ")");
    }
}
