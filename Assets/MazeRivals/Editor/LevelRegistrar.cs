using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// Mendaftarkan Level 1-4 (scene di Assets/Scenes/Level) ke LevelRegistry dan Build Settings.
// Level 1 dan 2 tanpa skill (perkenalan dan penerapan mekanik), Level 3 dan 4 dengan skill Trap dan Boost.
// Ganjil = mudah, genap = sulit. Level lama (Meja Dapur, Talenan) tidak dihapus, hanya tidak lagi ada di daftar menu.
public static class LevelRegistrar
{
    const string DataDir = "Assets/MazeRivals/Config/Level Data";
    const string RegistryPath = DataDir + "/LevelRegistry.asset";

    struct Info { public string name, desc; public bool skills; public float duration; }
    static readonly Info[] Infos =
    {
        new Info { name = "Level 1", desc = "Mudah. Kenali dasar: lubang, bumper, boost pad, dan genangan minyak. Tanpa skill.", skills = false, duration = 60f },
        new Info { name = "Level 2", desc = "Sulit. Semua mekanik papan dipakai lebih rapat. Tanpa skill.", skills = false, duration = 90f },
        new Info { name = "Level 3", desc = "Mudah. Kenali skill: Meja menyalakan kompor, Bola memakai boost.", skills = true, duration = 75f },
        new Info { name = "Level 4", desc = "Sulit. Banyak kompor yang menyala bersamaan, Bola harus lincah.", skills = true, duration = 90f },
    };

    [MenuItem("Tools/Maze Rivals/Level/Daftarkan Level 1-4 ke Registry", priority = 63)]
    static void Menu() => Register();

    public static void Register()
    {
        var registry = AssetDatabase.LoadAssetAtPath<LevelRegistry>(RegistryPath);
        if (registry == null) { LevelBuilderUtil.Log("Batal: LevelRegistry tidak ditemukan di " + RegistryPath); return; }

        var list = new List<LevelData>();
        for (int i = 0; i < Infos.Length; i++)
        {
            string scenePath = LevelBuilderUtil.Folder + "/Level " + (i + 1) + ".unity";
            var sceneAsset = AssetDatabase.LoadAssetAtPath<SceneAsset>(scenePath);
            if (sceneAsset == null) { LevelBuilderUtil.Log("Lewati " + Infos[i].name + ": scene belum ada."); continue; }

            string dataPath = DataDir + "/Level_" + (i + 1) + ".asset";
            var data = AssetDatabase.LoadAssetAtPath<LevelData>(dataPath);
            if (data == null) { data = ScriptableObject.CreateInstance<LevelData>(); AssetDatabase.CreateAsset(data, dataPath); }

            var so = new SerializedObject(data);
            so.FindProperty("levelName").stringValue = Infos[i].name;
            so.FindProperty("description").stringValue = Infos[i].desc;
            so.FindProperty("skillsEnabled").boolValue = Infos[i].skills;
            so.FindProperty("roundDuration").floatValue = Infos[i].duration;
            so.FindProperty("ambience").enumValueIndex = 1;                 // Kitchen
            so.FindProperty("hiddenInMenu").boolValue = false;
            so.FindProperty("ballSpawnPosition").vector3Value = new Vector3(10.5f, 6.5f, 5.45f);
            so.FindProperty("maxPitch").floatValue = 12f;
            so.FindProperty("maxRoll").floatValue = 12f;
            var sceneProp = so.FindProperty("scene");
            if (sceneProp != null)
            {
                var assetProp = sceneProp.FindPropertyRelative("asset");
                var guidProp = sceneProp.FindPropertyRelative("guid");
                if (assetProp != null) assetProp.objectReferenceValue = sceneAsset;
                if (guidProp != null) guidProp.stringValue = AssetDatabase.AssetPathToGUID(scenePath);
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(data);

            LevelBuilderUtil.AddToBuildSettings(scenePath);
            list.Add(data);
            LevelBuilderUtil.Log("Terdaftar: " + Infos[i].name + (Infos[i].skills ? " (dengan skill)" : " (tanpa skill)"));
        }

        if (list.Count == 0) { LevelBuilderUtil.Log("Tidak ada level yang terdaftar."); return; }
        var rso = new SerializedObject(registry);
        var arr = rso.FindProperty("levels");
        arr.arraySize = list.Count;
        for (int i = 0; i < list.Count; i++) arr.GetArrayElementAtIndex(i).objectReferenceValue = list[i];
        rso.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(registry);
        AssetDatabase.SaveAssets();
        LevelBuilderUtil.Log("Registry berisi " + list.Count + " level.");
    }
}
