using UnityEditor;
using UnityEngine;

// Level 3 (mudah, perkenalan skill): jalur U seperti Level 1, ditambah 4 kompor yang menyala saat pemain meja memakai Trap.
// Koordinat = lokal MejaPivot. Layar-kiri = +X, layar-kanan = -X, layar-atas = -Z.
public static class Level3Builder
{
    public const string Path = LevelBuilderUtil.Folder + "/Level 3.unity";

    [MenuItem("Tools/Maze Rivals/Level/Bangun Level 3 (skill, mudah)", priority = 61)]
    static void Menu() => Build();

    public static bool Build()
    {
        var scene = LevelBuilderUtil.PrepareFromLevel2(Path);
        if (scene == null) return false;
        if (LevelBuilderUtil.Pivot() == null) { LevelBuilderUtil.Log("Batal: MejaPivot tidak ada di scene."); return false; }

        LevelBuilderUtil.Remove("Pembatas_2", "Lubang_3", "Lubang_4", "Bumper_Gelas_2", "Bumper_Gelas_3", "Bumper_Gelas_4", "Busa_Sabun_1", "Busa_Sabun_2", "Genangan");

        LevelBuilderUtil.Move("Pembatas_1", 2f, 0f);
        LevelBuilderUtil.Move("BoostPad_Talenan", 7.0f, 4.0f);
        LevelBuilderUtil.Move("Lubang_1", -1.5f, 1.9f);
        LevelBuilderUtil.Move("Lubang_2", -1.5f, -5.6f);
        LevelBuilderUtil.Move("Bumper_Gelas_1", 6.5f, -3.5f);
        LevelBuilderUtil.Move("Zona_Finish", 10.3f, -4.8f);

        LevelBuilderUtil.AddStove("Kompor_1", 1.5f, 5.9f);
        LevelBuilderUtil.AddStove("Kompor_2", -5.5f, 5.3f);
        LevelBuilderUtil.AddStove("Kompor_3", 2.0f, -2.6f);
        LevelBuilderUtil.AddStove("Kompor_4", -6.0f, -4.2f);

        LevelBuilderUtil.Finish(scene.Value, Path);
        return true;
    }
}
