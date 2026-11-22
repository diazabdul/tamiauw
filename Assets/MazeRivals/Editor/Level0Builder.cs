using UnityEditor;
using UnityEngine;

// Level 0 (tutorial cutscene): papan kecil dengan 1 lubang, 1 boost pad, 1 kompor, 1 minyak, 1 lem, dan finish. Dipakai TutorialDirector.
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
        // Sumber: scene yang masih punya Genangan (minyak) dan Busa_Sabun (lem): Level 2, kalau tidak ada level UTS asli.
        string src = AssetDatabase.LoadAssetAtPath<SceneAsset>(LevelBuilderUtil.Level2Path) != null ? LevelBuilderUtil.Level2Path : "Assets/Scenes/Level_Playable_UTS.unity";
        var scene = LevelBuilderUtil.PrepareFrom(src, Path);
        if (scene == null) return false;
        if (LevelBuilderUtil.Pivot() == null) { LevelBuilderUtil.Log("Batal: MejaPivot tidak ada di scene."); return false; }

        LevelBuilderUtil.Remove("Pembatas_2", "Lubang_2", "Kompor_2", "Kompor_3", "Kompor_4", "Lubang_3", "Lubang_4", "Bumper_Gelas_1", "Bumper_Gelas_2", "Bumper_Gelas_3", "Bumper_Gelas_4", "Busa_Sabun_2");

        LevelBuilderUtil.Move("Pembatas_1", 2f, 0f);
        LevelBuilderUtil.Move("BoostPad_Talenan", 7.0f, 4.0f);
        LevelBuilderUtil.Move("Lubang_1", -1.5f, 1.9f);
        LevelBuilderUtil.Move("Zona_Finish", 10.3f, -4.8f);
        LevelBuilderUtil.Move("Genangan", 3.5f, -2.6f);        // minyak (Slippery), hanya aktif di tutorial bagian 2
        LevelBuilderUtil.Move("Busa_Sabun_1", -4.0f, -3.0f);   // lem (Sticky), hanya aktif di tutorial bagian 2
        foreach (string n in new[] { "Genangan", "Busa_Sabun_1" })
        {
            var zt = LevelBuilderUtil.Find(n);
            if (zt != null) zt.gameObject.SetActive(true);   // scene sumber menyimpan lem dalam keadaan nonaktif
        }
        if (LevelBuilderUtil.Find("Kompor_1") == null) LevelBuilderUtil.AddStove("Kompor_1", 1.5f, 5.9f);

        LevelBuilderUtil.Finish(scene.Value, Path);
        return true;
    }
}
