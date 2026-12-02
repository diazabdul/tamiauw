using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Alat bersama untuk membangun Level 1, 3, dan 4 dari scene Level 2 (gaya Mint & Krem yang sama).
// Aman untuk dijalankan: menolak jalan kalau ada scene yang belum disimpan, dan hanya membuat file scene baru.
public static class LevelBuilderUtil
{
    public const string Folder = "Assets/Scenes/Level";
    public const string Level2Path = Folder + "/Level 2.unity";
    const string LogPath = "Captures/level_builder.log";

    public static void Log(string msg)
    {
        Debug.Log("[Level] " + msg);
        try
        {
            Directory.CreateDirectory("Captures");
            File.AppendAllText(LogPath, System.DateTime.Now.ToString("HH:mm:ss") + "  " + msg + "\n");
        }
        catch { }
    }

    public static bool AnySceneDirty()
    {
        for (int i = 0; i < EditorSceneManager.sceneCount; i++)
            if (EditorSceneManager.GetSceneAt(i).isDirty) return true;
        return false;
    }

    // Salin Level 2 ke scene baru lalu buka. Mengembalikan scene, atau null kalau tidak aman/tidak bisa.
    public static UnityEngine.SceneManagement.Scene? PrepareFromLevel2(string newPath) => PrepareFrom(Level2Path, newPath);

    // Sama seperti PrepareFromLevel2 tetapi dengan scene sumber lain (mis. Level 3 kalau Level 2 sudah tidak ada).
    public static UnityEngine.SceneManagement.Scene? PrepareFrom(string sourcePath, string newPath)
    {
        if (EditorApplication.isPlaying || EditorApplication.isCompiling) { Log("Batal: Unity sedang Play atau compile."); return null; }
        if (AnySceneDirty()) { Log("Batal: ada scene yang belum disimpan. Simpan dulu (Ctrl+S) lalu jalankan lagi."); return null; }
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(sourcePath) == null) { Log("Batal: " + sourcePath + " tidak ditemukan."); return null; }

        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(newPath) != null)
            AssetDatabase.DeleteAsset(newPath);   // bangun ulang dari awal
        if (!AssetDatabase.CopyAsset(sourcePath, newPath)) { Log("Batal: gagal menyalin scene ke " + newPath); return null; }
        AssetDatabase.Refresh();
        return EditorSceneManager.OpenScene(newPath, OpenSceneMode.Single);
    }

    public static Transform Pivot() { var g = GameObject.Find("MejaPivot"); return g != null ? g.transform : null; }

    // Pindahkan objek ke (x, z) dalam koordinat lokal MejaPivot; tinggi (y) dipertahankan.
    public static void PlaceXZ(Transform t, float x, float z)
    {
        Transform pivot = Pivot();
        Vector3 local = pivot.InverseTransformPoint(t.position);
        t.position = pivot.TransformPoint(new Vector3(x, local.y, z));
    }

    public static Transform Find(string name)
    {
        Transform pivot = Pivot();
        foreach (Transform t in pivot.GetComponentsInChildren<Transform>(true))
            if (t != null && t.name == name) return t;
        return null;
    }

    public static void Remove(params string[] names)
    {
        foreach (string n in names)
        {
            Transform t = Find(n);
            if (t != null) Object.DestroyImmediate(t.gameObject);
            else Log("Peringatan: objek '" + n + "' tidak ditemukan.");
        }
    }

    public static void Move(string name, float x, float z)
    {
        Transform t = Find(name);
        if (t == null) { Log("Peringatan: objek '" + name + "' tidak ditemukan."); return; }
        PlaceXZ(t, x, z);
    }

    // Tambah kompor (StoveTrap) di (x, z) lokal meja, menempel di permukaan meja.
    public static void AddStove(string name, float x, float z)
    {
        Transform pivot = Pivot();
        TableSurface surface = pivot.GetComponentInChildren<TableSurface>(true);
        if (surface == null) surface = Object.FindObjectOfType<TableSurface>();
        if (surface == null) { Log("Peringatan: TableSurface tidak ditemukan, kompor '" + name + "' dilewati."); return; }
        var go = new GameObject(name);
        go.transform.SetParent(pivot, false);
        go.transform.position = surface.transform.TransformPoint(new Vector3(x, surface.surfaceHeight + 0.02f, z));
        go.transform.rotation = surface.transform.rotation;
        go.AddComponent<StoveTrap>();
    }

    public static void Finish(UnityEngine.SceneManagement.Scene scene, string path)
    {
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, path);
        AddToBuildSettings(path);
        AssetDatabase.SaveAssets();
        Log("Selesai: " + path);
    }

    public static void AddToBuildSettings(string path)
    {
        var list = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        foreach (var s in list) if (s.path == path) { s.enabled = true; EditorBuildSettings.scenes = list.ToArray(); return; }
        list.Add(new EditorBuildSettingsScene(path, true));
        EditorBuildSettings.scenes = list.ToArray();
    }
}
