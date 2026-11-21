using UnityEditor;
using UnityEngine;

// Level 1 (mudah, tanpa skill): perkenalan mekanik dasar. Dibangun dari Level 2 dengan tata letak yang jauh lebih sederhana.
//   Satu pembatas membagi papan jadi dua lajur (jalur U): bawah dari kiri ke kanan layar, celah di kanan, lalu atas kembali ke kiri.
//   Isi: 2 lubang, 1 bumper kaleng, 1 boost pad, 1 genangan minyak, finish di kiri atas.
//   Koordinat = lokal MejaPivot. Layar-kiri = +X, layar-kanan = -X, layar-atas = -Z.
public static class Level1Builder
{
    public const string Path = LevelBuilderUtil.Folder + "/Level 1.unity";

    [MenuItem("Tools/Maze Rivals/Level/Bangun Level 1 (mudah)", priority = 60)]
    static void Menu() => Build();

    public static bool Build()
    {
        var scene = LevelBuilderUtil.PrepareFromLevel2(Path);
        if (scene == null) return false;
        if (LevelBuilderUtil.Pivot() == null) { LevelBuilderUtil.Log("Batal: MejaPivot tidak ada di scene."); return false; }

        LevelBuilderUtil.Remove("Pembatas_2", "Lubang_3", "Lubang_4", "Bumper_Gelas_2", "Bumper_Gelas_3", "Bumper_Gelas_4", "Busa_Sabun_1", "Busa_Sabun_2");

        // Pembatas_1 berukuran 20 x 0.4: z=0 membelah papan, celah di sisi kanan layar (x < -8).
        LevelBuilderUtil.Move("Pembatas_1", 2f, 0f);

        // Lajur bawah (z 0.2..7.8): boost pad lalu satu lubang di tepi lajur.
        LevelBuilderUtil.Move("BoostPad_Talenan", 3.0f, 5.4f);
        LevelBuilderUtil.Move("Lubang_1", -3.5f, 2.0f);

        // Lajur atas (z -7.8..-0.2): genangan minyak dekat celah, bumper, satu lubang, lalu finish di kiri.
        LevelBuilderUtil.Move("Genangan", -6.5f, -3.6f);
        LevelBuilderUtil.Move("Lubang_2", -1.0f, -4.4f);
        LevelBuilderUtil.Move("Bumper_Gelas_1", 5.5f, -3.8f);
        LevelBuilderUtil.Move("Zona_Finish", 10.3f, -4.8f);

        LevelBuilderUtil.Finish(scene.Value, Path);
        return true;
    }
}
