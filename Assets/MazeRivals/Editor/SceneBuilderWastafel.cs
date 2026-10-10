using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;

// Greybox level Wastafel: meja 24 x 16 (3:2), jalur S tiga lajur, semua mekanik environment.
// Dibuat sekali; setelah itu diedit manual. Membangun ulang MENIMPA scene yang ada.
public class SceneBuilderWastafel
{
    const string ScenePath = "Assets/Scenes/Level_Wastafel.unity";
    const string DataPath = "Assets/MazeRivals/Config/Level_Wastafel.asset";
    const string MatDir = "Assets/MazeRivals/Materials";
    const float SurfaceY = 0.1f;

    [MenuItem("Tools/Maze Rivals/Build Greybox - Level Wastafel", priority = 23)]
    static void Build()
    {
        if (File.Exists(ScenePath) && !EditorUtility.DisplayDialog("Level Wastafel sudah ada",
            "Membangun ulang akan MENIMPA scene dan semua perubahan manualmu. Lanjutkan?", "Timpa", "Batal"))
            return;

        if (!Directory.Exists(MatDir)) Directory.CreateDirectory(MatDir);

        SceneBuilderLevel.ScaffoldLevelScene(ScenePath, "Wastafel", new Vector2(24f, 16f));

        var scene = EditorSceneManager.GetActiveScene();
        GameObject pivotGO = GameObject.Find("MejaPivot");
        if (pivotGO == null)
        {
            Debug.LogError("MejaPivot tidak ditemukan setelah scaffold.");
            return;
        }
        Transform pivot = pivotGO.transform;

        Transform counter = pivot.Find("TableSurface_Placeholder");
        if (counter != null)
            counter.GetComponent<Renderer>().sharedMaterial =
                SceneBuilderSandbox.GetOrCreateMaterial(MatDir + "/Wastafel_Counter.mat", new Color(0.8f, 0.83f, 0.88f));

        Material wallMat = SceneBuilderSandbox.GetOrCreateMaterial(MatDir + "/Wastafel_Dinding.mat", new Color(0.45f, 0.5f, 0.56f));
        Material tapMat = SceneBuilderSandbox.GetOrCreateMaterial(MatDir + "/Wastafel_Keran.mat", new Color(0.72f, 0.74f, 0.78f));

        // Finish di ujung lajur 3 (kiri-bawah di peta plane)
        ConfigureFinish(pivot);

        GameObject env = new GameObject("Environment");
        env.transform.SetParent(pivot, false);

        // ============================================================
        // Pembatas lajur (jalur S): lajur 1 → kiri → lajur 2 → kanan → lajur 3 → finish
        // ============================================================
        GameObject walls = new GameObject("Pembatas");
        walls.transform.SetParent(env.transform, false);
        CreateWall(walls.transform, "Pembatas_1", new Vector2(2f, 2.7f), new Vector2(20f, 0.4f), 1f, wallMat);
        CreateWall(walls.transform, "Pembatas_2", new Vector2(-2f, -2.7f), new Vector2(20f, 0.4f), 1f, wallMat);

        // ============================================================
        // Lajur 1: pembuka (busa, boost pad, keran sebagai penyempit, bumper)
        // ============================================================
        SceneBuilderSandbox.CreateZone(env.transform, "Busa_Sabun_1", ZoneType.Sticky, ZoneShape.Circle,
            new Vector2(6f, 5.5f), 1.6f, Vector2.zero, 0f, 5f, new Color(0.92f, 0.96f, 1f));
        SceneBuilderSandbox.CreateZone(env.transform, "BoostPad_Talenan", ZoneType.BoostPad, ZoneShape.Box,
            new Vector2(1.5f, 5.45f), 0f, new Vector2(2.6f, 2.2f), -90f, 6f, new Color(0.2f, 0.9f, 0.3f));
        CreateWall(env.transform, "Keran", new Vector2(-4f, 6.7f), new Vector2(1.6f, 2.4f), 1.6f, tapMat);
        SceneBuilderSandbox.CreateBumper(env.transform, "Bumper_Gelas_1", new Vector2(-7.5f, 5f), 0.7f, 9f);

        // ============================================================
        // Lajur 2: bak cuci (genangan, lubang, ladang bumper)
        // ============================================================
        SceneBuilderSandbox.CreateZone(env.transform, "Genangan", ZoneType.Slippery, ZoneShape.Circle,
            new Vector2(-7f, 0f), 2f, Vector2.zero, 0f, 0f, new Color(0.3f, 0.6f, 1f));
        SceneBuilderSandbox.CreateHole(env.transform, "Lubang_1", new Vector2(-3f, -1f), 0.9f);
        SceneBuilderSandbox.CreateBumper(env.transform, "Bumper_Gelas_2", new Vector2(0f, 1f), 0.7f, 9f);
        SceneBuilderSandbox.CreateBumper(env.transform, "Bumper_Gelas_3", new Vector2(2.8f, -0.8f), 0.7f, 9f);
        SceneBuilderSandbox.CreateBumper(env.transform, "Bumper_Gelas_4", new Vector2(5.5f, 0.9f), 0.7f, 9f);
        SceneBuilderSandbox.CreateHole(env.transform, "Lubang_2", new Vector2(6.5f, -1.2f), 0.8f);

        // ============================================================
        // Lajur 3: dasar bak (aliran air melawan arah, lubang zigzag, busa sebelum finish)
        // ============================================================
        SceneBuilderSandbox.CreateZone(env.transform, "Aliran_Keran", ZoneType.Fan, ZoneShape.Box,
            new Vector2(5f, -5.45f), 0f, new Vector2(4f, 4f), 90f, 4f, new Color(0.6f, 0.8f, 0.9f));
        SceneBuilderSandbox.CreateHole(env.transform, "Lubang_3", new Vector2(0.5f, -4.3f), 1f);
        SceneBuilderSandbox.CreateHole(env.transform, "Lubang_4", new Vector2(-3.5f, -6.4f), 1f);
        SceneBuilderSandbox.CreateZone(env.transform, "Busa_Sabun_2", ZoneType.Sticky, ZoneShape.Circle,
            new Vector2(-7.5f, -5.45f), 1.5f, Vector2.zero, 0f, 4f, new Color(0.92f, 0.96f, 1f));

        EditorSceneManager.SaveScene(scene);

        ConfigureLevelData();

        AssetDatabase.Refresh();
        Debug.Log("Greybox Level Wastafel dibuat di " + ScenePath + ". Jalankan Generate Lighting sebelum bermain.");
    }

    static void ConfigureFinish(Transform pivot)
    {
        Transform finish = pivot.Find("Zona_Finish");
        if (finish == null) return;

        finish.localPosition = new Vector3(-10.8f, 0.5f, -5.35f);
        finish.GetComponent<BoxCollider>().size = new Vector3(2.4f, 1f, 4.8f);

        GameObject visual = GameObject.CreatePrimitive(PrimitiveType.Cube);
        visual.transform.localScale = new Vector3(2.4f, 0.04f, 4.8f);
        SceneBuilderSandbox.PrepareVisual(visual, finish, new Vector3(0f, SurfaceY - 0.5f + 0.02f, 0f),
            SceneBuilderSandbox.GetOrCreateMaterial(MatDir + "/Wastafel_Finish.mat", new Color(0.3f, 0.85f, 0.4f)));
    }

    static void ConfigureLevelData()
    {
        LevelData data = AssetDatabase.LoadAssetAtPath<LevelData>(DataPath);
        if (data == null)
        {
            Debug.LogWarning("LevelData Wastafel tidak ditemukan di " + DataPath);
            return;
        }

        data.levelName = "Wastafel";
        data.ballSpawnPosition = new Vector3(10.5f, 6.5f, 5.45f);
        data.roundDuration = 90f;
        data.description = "Greybox. Jalur S tiga lajur dengan semua mekanik environment.";
        EditorUtility.SetDirty(data);
        AssetDatabase.SaveAssets();
    }

    static void CreateWall(Transform parent, string name, Vector2 center, Vector2 size, float height, Material mat)
    {
        GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
        wall.name = name;
        wall.transform.SetParent(parent, false);
        wall.transform.localPosition = new Vector3(center.x, SurfaceY + height * 0.5f, center.y);
        wall.transform.localScale = new Vector3(size.x, height, size.y);
        wall.GetComponent<Renderer>().sharedMaterial = mat;
        wall.AddComponent<TableWall>();
    }
}
