using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Memasang lingkungan dapur (konter, backsplash, props), kucing MEJA, kucing BOLA, penanda peran dan uap panci
// ke scene Level_Playable_UTS. Aman dijalankan ulang: objek hasil sebelumnya diganti.
public static class LevelIntegrationBuilder
{
    const string ScenePath = "Assets/Scenes/Level_Playable_UTS.unity";
    const string EnvName = "Lingkungan_Dapur";

    [MenuItem("Tools/Maze Rivals/Pasang Kucing + Dapur ke Level_Playable_UTS", priority = 32)]
    static void Build()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        GameObject pivotGO = GameObject.Find("MejaPivot");
        if (pivotGO == null)
        {
            EditorUtility.DisplayDialog("Integrasi Level", "MejaPivot tidak ditemukan di " + ScenePath, "OK");
            return;
        }
        Transform pivot = pivotGO.transform;

        GameObject old = GameObject.Find(EnvName);
        if (old != null) Object.DestroyImmediate(old);

        ShowcaseSceneBuilder.BuildKitchenEnv(pivot, EnvName);

        // kucing meja (membuat juga alas konter bila withPerch=true; di sini ubin konter sudah jadi alasnya)
        TableCatPresenter table = CatStageBuilder.InstallCat(pivot, false, false);
        if (table == null) return;
        TableCatPresenter ball = CatStageBuilder.InstallCat(pivot, false, true);
        if (ball == null) return;

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Selection.activeGameObject = table.gameObject;
        Debug.Log("Level_Playable_UTS: lingkungan dapur, KucingMeja dan KucingBola dipasang dan scene disimpan. Tekan Play.");
    }
}
