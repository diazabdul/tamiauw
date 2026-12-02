using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Menu Play Scene.
// - Play Current Scene: memainkan scene level yang sedang dibuka lewat Bootstrapper (HUD, menu, replay normal).
//   Level yang belum terdaftar didaftarkan SEMENTARA (tidak ada asset yang dibuat; Build Settings dipulihkan setelah Play).
// - Register Current Scene as Level: pendaftaran permanen (LevelData + LevelRegistry + Build Settings).
[InitializeOnLoad]
public static class PlaySceneMenu
{
    const int BasePriority = 100;
    const string BootstrapperPath = "Assets/Scenes/Bootstrapper.unity";
    const string RegistryPath = "Assets/MazeRivals/Config/Level Data/LevelRegistry.asset";
    const string GameConfigPath = "Assets/MazeRivals/Config/GameConfig.asset";
    const string CleanupKey = "MazeRivals.PlayCleanup";
    const string SpawnMarkerName = "BallStart";

    // Scene non-level: dimainkan apa adanya.
    static readonly string[] NonLevelScenes = { "Bootstrapper", "MainMenu", "ControllerTest" };

    [Serializable]
    class CleanupState
    {
        public string[] paths;
        public bool[] enabled;
    }

    static PlaySceneMenu()
    {
        EditorApplication.playModeStateChanged += OnPlayModeChanged;

        // Sisa dari sesi yang terputus (crash/recompile saat Play): pulihkan begitu kembali ke Edit Mode.
        if (SessionState.GetString(CleanupKey, "") != "" && !EditorApplication.isPlayingOrWillChangePlaymode)
            RestoreAfterPlay();
    }

    static void OnPlayModeChanged(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.EnteredEditMode)
            RestoreAfterPlay();
    }

    // ================================================================
    // Menu tetap
    // ================================================================

    [MenuItem("Tools/Maze Rivals/Play Scene/From Bootstrapper (Normal)", priority = BasePriority)]
    static void PlayFromBootstrapper()
    {
        if (!File.Exists(BootstrapperPath))
        {
            EditorUtility.DisplayDialog("Error", "Bootstrapper scene belum ada. Jalankan Build All dulu.", "OK");
            return;
        }
        PlayScene(BootstrapperPath);
    }

    [MenuItem("Tools/Maze Rivals/Play Scene/MainMenu", priority = BasePriority + 1)]
    static void PlayMainMenu()
    {
        PlayScene("Assets/Scenes/MainMenu.unity");
    }

    [MenuItem("Tools/Maze Rivals/Play Scene/Controller Test", priority = BasePriority + 20)]
    static void PlayControllerTest()
    {
        PlayScene("Assets/Scenes/ControllerTest.unity");
    }

    static void PlayScene(string scenePath)
    {
        if (!File.Exists(scenePath))
        {
            EditorUtility.DisplayDialog("Error", "Scene tidak ditemukan: " + scenePath, "OK");
            return;
        }

        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Error", "Tidak bisa ganti scene saat Play Mode aktif.", "OK");
            return;
        }

        EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo();
        EditorSceneManager.OpenScene(scenePath);
        EditorApplication.isPlaying = true;
    }

    // ================================================================
    // Play Current Scene
    // ================================================================

    [MenuItem("Tools/Maze Rivals/Play Scene/Play Current Scene", priority = BasePriority + 2)]
    static void PlayCurrentScene()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Play Current Scene", "Hentikan Play Mode dulu.", "OK");
            return;
        }

        var scene = EditorSceneManager.GetActiveScene();
        if (string.IsNullOrEmpty(scene.path))
        {
            EditorUtility.DisplayDialog("Play Current Scene", "Simpan scene ini dulu (File > Save As).", "OK");
            return;
        }

        if (Array.IndexOf(NonLevelScenes, scene.name) >= 0)
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorApplication.isPlaying = true;
            return;
        }

        if (!File.Exists(BootstrapperPath))
        {
            EditorUtility.DisplayDialog("Play Current Scene", "Bootstrapper scene belum ada. Jalankan Build All dulu.", "OK");
            return;
        }

        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        if (!ValidateScene(scene, "Play Current Scene")) return;

        var request = new EditorPlayRequest.Request { sceneName = scene.name };

        LevelData registered = FindRegistered(scene.path);
        if (registered == null)
        {
            // Level belum terdaftar: LevelData sementara di memori, tidak ada asset yang dibuat.
            if (!ResolveSpawn(scene, "Play Current Scene", out Vector2 spawn)) return;

            GameConfig config = AssetDatabase.LoadAssetAtPath<GameConfig>(GameConfigPath);
            request.temporary = true;
            request.levelName = PrettyName(scene.name);
            request.spawnX = spawn.x;
            request.spawnZ = spawn.y;
            request.roundDuration = 0f;
            request.maxPitch = request.maxRoll = config != null ? config.maxTiltAngle : 12f;
        }

        EnsureInBuildSettingsTemporarily(new[] { BootstrapperPath, scene.path });

        EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(BootstrapperPath);
        SessionState.SetString(EditorPlayRequest.Key, JsonUtility.ToJson(request));

        Debug.Log("Play Current Scene: " + scene.name + (registered == null ? " (level uji sementara, tidak terdaftar)" : " (terdaftar)") + " lewat Bootstrapper.");
        EditorApplication.isPlaying = true;
    }

    // Menambahkan scene ke Build Settings hanya selama Play; daftar asli disimpan untuk dipulihkan.
    static void EnsureInBuildSettingsTemporarily(string[] paths)
    {
        EditorBuildSettingsScene[] original = EditorBuildSettings.scenes;
        var list = new List<EditorBuildSettingsScene>(original);
        bool changed = false;

        foreach (string path in paths)
        {
            int index = list.FindIndex(s => s.path == path);
            if (index >= 0 && list[index].enabled) continue;

            if (index >= 0) list.RemoveAt(index);
            list.Add(new EditorBuildSettingsScene(path, true));
            changed = true;
        }

        if (!changed) return;

        var state = new CleanupState
        {
            paths = new string[original.Length],
            enabled = new bool[original.Length],
        };
        for (int i = 0; i < original.Length; i++)
        {
            state.paths[i] = original[i].path;
            state.enabled[i] = original[i].enabled;
        }

        SessionState.SetString(CleanupKey, JsonUtility.ToJson(state));
        EditorBuildSettings.scenes = list.ToArray();
    }

    static void RestoreAfterPlay()
    {
        EditorSceneManager.playModeStartScene = null;

        string json = SessionState.GetString(CleanupKey, "");
        if (string.IsNullOrEmpty(json)) return;
        SessionState.EraseString(CleanupKey);

        CleanupState state = JsonUtility.FromJson<CleanupState>(json);
        if (state == null || state.paths == null) return;

        var restored = new EditorBuildSettingsScene[state.paths.Length];
        for (int i = 0; i < restored.Length; i++)
            restored[i] = new EditorBuildSettingsScene(state.paths[i], state.enabled[i]);
        EditorBuildSettings.scenes = restored;
    }

    // ================================================================
    // Register Current Scene as Level
    // ================================================================

    [MenuItem("Tools/Maze Rivals/Play Scene/Register Current Scene as Level", priority = BasePriority + 3)]
    static void RegisterCurrentScene()
    {
        const string title = "Register Current Scene as Level";

        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog(title, "Hentikan Play Mode dulu.", "OK");
            return;
        }

        var scene = EditorSceneManager.GetActiveScene();
        if (string.IsNullOrEmpty(scene.path))
        {
            EditorUtility.DisplayDialog(title, "Simpan scene ini dulu (File > Save As).", "OK");
            return;
        }

        if (Array.IndexOf(NonLevelScenes, scene.name) >= 0)
        {
            EditorUtility.DisplayDialog(title, "Scene '" + scene.name + "' bukan scene level.", "OK");
            return;
        }

        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        if (!ValidateScene(scene, title)) return;

        string dataPath = "Assets/MazeRivals/Config/" + scene.name + ".asset";
        LevelData data = AssetDatabase.LoadAssetAtPath<LevelData>(dataPath) ?? FindRegistered(scene.path);
        bool isNew = data == null;

        if (isNew)
        {
            if (!ResolveSpawn(scene, title, out Vector2 spawn)) return;

            bool show = EditorUtility.DisplayDialog(title, "Tampilkan level ini di Level Select?\n\n" +
                "Pilih 'Sembunyikan' untuk level uji: tetap bisa dimainkan lewat Play Current Scene.", "Tampilkan", "Sembunyikan");

            GameConfig config = AssetDatabase.LoadAssetAtPath<GameConfig>(GameConfigPath);
            data = ScriptableObject.CreateInstance<LevelData>();
            data.levelName = PrettyName(scene.name);
            data.ballSpawnPosition = new Vector3(spawn.x, 0f, spawn.y);
            data.roundDuration = 0f;
            data.maxPitch = data.maxRoll = config != null ? config.maxTiltAngle : 12f;
            data.hiddenInMenu = !show;
            AssetDatabase.CreateAsset(data, dataPath);
        }
        else if (TryReadSpawnMarker(out Vector2 markerSpawn))
        {
            // Level sudah ada: posisi start hanya diperbarui kalau objek BallStart ada di scene.
            data.ballSpawnPosition = new Vector3(markerSpawn.x, 0f, markerSpawn.y);
        }

        SetSceneGuid(data, scene.path);
        EditorUtility.SetDirty(data);

        LevelRegistry registry = SceneBuilderBootstrapper.GetOrCreateRegistry(RegistryPath);
        SceneBuilderBootstrapper.RegisterLevel(registry, data);
        SceneBuilderBootstrapper.SyncBuildSettings();
        AssetDatabase.SaveAssets();

        Debug.Log("Level '" + data.levelName + "' " + (isNew ? "didaftarkan" : "diperbarui") + ": " + AssetDatabase.GetAssetPath(data) +
            " | spawn bola (" + data.ballSpawnPosition.x.ToString("F2") + ", " + data.ballSpawnPosition.z.ToString("F2") + ")" +
            (data.hiddenInMenu ? " | disembunyikan dari Level Select" : ""));

        if (Lightmapping.lightingDataAsset == null &&
            EditorUtility.DisplayDialog(title, "Scene ini belum punya Lighting Data. Tanpa itu tampilannya di game bisa lebih gelap/datar daripada di editor.\n\nJalankan Generate Lighting sekarang?", "Generate", "Nanti"))
        {
            EditorApplication.ExecuteMenuItem("Tools/Maze Rivals/Generate Lighting (Open Scene)");
        }

        EditorUtility.DisplayDialog(title, "Level '" + data.levelName + "' siap dimainkan lewat game utuh (Bootstrapper).", "OK");
    }

    // ================================================================
    // Validasi, spawn, dan helper
    // ================================================================

    // Mengembalikan false (dengan dialog) bila ada syarat wajib yang tidak terpenuhi.
    static bool ValidateScene(UnityEngine.SceneManagement.Scene scene, string title)
    {
        var errors = new List<string>();
        var warnings = new List<string>();

        if (UnityEngine.Object.FindObjectOfType<TableController>() == null) errors.Add("TableController (di MejaPivot)");
        if (UnityEngine.Object.FindObjectOfType<TableSurface>() == null) errors.Add("TableSurface (di MejaPivot)");
        if (UnityEngine.Object.FindObjectOfType<FinishZone>() == null) errors.Add("FinishZone (Zona_Finish)");
        if (UnityEngine.Object.FindObjectOfType<FallZone>() == null) errors.Add("FallZone (Zona_Jatuh)");
        if (UnityEngine.Object.FindObjectOfType<Camera>() == null) errors.Add("Camera (tanpa kamera layar kosong; Bootstrapper tidak punya kamera)");

        if (UnityEngine.Object.FindObjectOfType<TableWall>() == null) warnings.Add("Tidak ada TableWall: bola tidak punya dinding.");
        if (UnityEngine.Object.FindObjectOfType<AudioListener>() == null) warnings.Add("Tidak ada AudioListener: tidak ada suara.");
        if (Lightmapping.lightingDataAsset == null) warnings.Add("Belum ada Lighting Data (jalankan Generate Lighting): tampilan bisa lebih gelap/datar.");

        if (errors.Count > 0)
        {
            EditorUtility.DisplayDialog(title, "Scene '" + scene.name + "' belum bisa dimainkan. Komponen wajib yang tidak ditemukan:\n\n- " +
                string.Join("\n- ", errors), "OK");
            return false;
        }

        if (warnings.Count > 0)
            Debug.LogWarning("Peringatan scene '" + scene.name + "':\n- " + string.Join("\n- ", warnings));

        return true;
    }

    // Posisi start bola (koordinat lokal meja, x dan z): dari objek BallStart bila ada, kalau tidak lewat dialog.
    static bool ResolveSpawn(UnityEngine.SceneManagement.Scene scene, string title, out Vector2 spawn)
    {
        if (!TryReadSpawnMarker(out spawn))
        {
            string input = EditorInputDialog.Show("Posisi start bola",
                "Isi x, z (koordinat lokal meja), mis. 10.5, 5.4.\nTip: buat objek kosong bernama '" + SpawnMarkerName + "' di scene agar tidak perlu mengetik.",
                "0, 0");
            if (input == null) return false;

            if (!TryParseVector2(input, out spawn))
            {
                EditorUtility.DisplayDialog(title, "Format salah. Tulis dua angka dipisah koma, mis. 10.5, 5.4", "OK");
                return false;
            }
        }

        TableSurface surface = UnityEngine.Object.FindObjectOfType<TableSurface>();
        if (surface != null && !surface.Contains(spawn))
        {
            EditorUtility.DisplayDialog(title, "Posisi start (" + spawn.x.ToString("F2") + ", " + spawn.y.ToString("F2") +
                ") berada di luar area meja. Bola akan langsung jatuh. Periksa posisinya.", "OK");
            return false;
        }

        return true;
    }

    static bool TryReadSpawnMarker(out Vector2 spawn)
    {
        spawn = Vector2.zero;
        GameObject marker = GameObject.Find(SpawnMarkerName);
        TableSurface surface = UnityEngine.Object.FindObjectOfType<TableSurface>();
        if (marker == null || surface == null) return false;

        Vector3 local = surface.transform.InverseTransformPoint(marker.transform.position);
        spawn = new Vector2(local.x, local.z);
        return true;
    }

    static bool TryParseVector2(string text, out Vector2 value)
    {
        value = Vector2.zero;
        string[] parts = text.Split(new[] { ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length != 2) return false;

        if (!float.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out float x)) return false;
        if (!float.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float z)) return false;

        value = new Vector2(x, z);
        return true;
    }

    static string PrettyName(string sceneName)
    {
        string name = sceneName.StartsWith("Level_") ? sceneName.Substring(6) : sceneName;
        return name.Replace('_', ' ');
    }

    // Level di registry yang menunjuk scene ini (dicocokkan lewat GUID scene).
    static LevelData FindRegistered(string scenePath)
    {
        string guid = AssetDatabase.AssetPathToGUID(scenePath);
        var registry = AssetDatabase.LoadAssetAtPath<LevelRegistry>(RegistryPath);
        if (registry == null || registry.levels == null || string.IsNullOrEmpty(guid)) return null;

        foreach (LevelData level in registry.levels)
        {
            if (level == null) continue;
            SerializedProperty prop = new SerializedObject(level).FindProperty("scene.guid");
            if (prop != null && prop.stringValue == guid) return level;
        }
        return null;
    }

    static void SetSceneGuid(LevelData data, string scenePath)
    {
        var so = new SerializedObject(data);
        SerializedProperty prop = so.FindProperty("scene.guid");
        if (prop == null)
        {
            Debug.LogWarning("Field SceneReference.guid tidak ditemukan di LevelData; versi paket SceneReference berubah?");
            return;
        }
        prop.stringValue = AssetDatabase.AssetPathToGUID(scenePath);
        so.ApplyModifiedPropertiesWithoutUndo();
    }
}
