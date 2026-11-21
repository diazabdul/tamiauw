using UnityEditor;
using UnityEngine;

// Level 0 (tutorial cutscene): papan kecil dengan 1 lubang, 1 boost pad, 1 kompor, dan finish. Dipakai TutorialDirector.
// Koordinat = lokal MejaPivot, sama dengan Level 3 (tata letak jalur U) tetapi hanya berisi satu contoh tiap mekanik.
public static class Level0Builder
{
    public const string Path = LevelBuilderUtil.Folder + "/Level 0.unity";

    [MenuItem("Tools/Maze Rivals/Level/Bangun + Daftarkan Level 0 (tutorial)", priority = 60)]
    static void Menu()
    {
        if (Build()) LevelRegistrar.Register();
    }

    public static bool Build()
    {
        // Sumber: Level 3 (sudah berisi kompor dan tata letak jalur U); kalau tidak ada, Level 2.
        string src = AssetDatabase.LoadAssetAtPath<SceneAsset>(Level3Builder.Path) != null ? Level3Builder.Path : LevelBuilderUtil.Level2Path;
        var scene = LevelBuilderUtil.PrepareFrom(src, Path);
        if (scene == null) return false;
        if (LevelBuilderUtil.Pivot() == null) { LevelBuilderUtil.Log("Batal: MejaPivot tidak ada di scene."); return false; }

        LevelBuilderUtil.Remove("Pembatas_2", "Lubang_2", "Kompor_2", "Kompor_3", "Kompor_4", "Lubang_3", "Lubang_4", "Bumper_Gelas_1", "Bumper_Gelas_2", "Bumper_Gelas_3", "Bumper_Gelas_4", "Busa_Sabun_1", "Busa_Sabun_2", "Genangan");

        LevelBuilderUtil.Move("Pembatas_1", 2f, 0f);
        LevelBuilderUtil.Move("BoostPad_Talenan", 7.0f, 4.0f);
        LevelBuilderUtil.Move("Lubang_1", -1.5f, 1.9f);
        LevelBuilderUtil.Move("Zona_Finish", 10.3f, -4.8f);
        if (LevelBuilderUtil.Find("Kompor_1") == null) LevelBuilderUtil.AddStove("Kompor_1", 1.5f, 5.9f);

        LevelBuilderUtil.Finish(scene.Value, Path);
        return true;
    }
}
