using UnityEditor;
using UnityEngine;

// Level 4 (sulit, skill): jalur S seperti Level 2, lem dan satu lubang dihapus, ditambah 6 kompor.
// Koordinat = lokal MejaPivot. Layar-kiri = +X, layar-kanan = -X, layar-atas = -Z.
public static class Level4Builder
{
    public const string Path = LevelBuilderUtil.Folder + "/Level 4.unity";

    [MenuItem("Tools/Maze Rivals/Level/Bangun Level 4 (skill, sulit)", priority = 62)]
    static void Menu() => Build();

    public static bool Build()
    {
        var scene = LevelBuilderUtil.PrepareFromLevel2(Path);
        if (scene == null) return false;
        if (LevelBuilderUtil.Pivot() == null) { LevelBuilderUtil.Log("Batal: MejaPivot tidak ada di scene."); return false; }

        LevelBuilderUtil.Remove("Busa_Sabun_1", "Busa_Sabun_2", "Lubang_4");

        LevelBuilderUtil.AddStove("Kompor_1", 8.3f, 3.9f);
        LevelBuilderUtil.AddStove("Kompor_2", 0.5f, 4.4f);
        LevelBuilderUtil.AddStove("Kompor_3", -4.0f, 6.4f);
        LevelBuilderUtil.AddStove("Kompor_4", 3.5f, 1.4f);
        LevelBuilderUtil.AddStove("Kompor_5", -5.5f, -1.7f);
        LevelBuilderUtil.AddStove("Kompor_6", -0.5f, -4.0f);

        LevelBuilderUtil.Finish(scene.Value, Path);
        return true;
    }
}
