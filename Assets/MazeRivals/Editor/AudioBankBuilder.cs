using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Membangun SoundBank dari Assets/Audio berdasarkan penamaan file, dan memasang AudioManager ke Bootstrapper.
// Membangun ulang hanya memperbarui CLIP (dan menambah ID baru). Volume/pitch/jeda yang kamu ubah manual tidak ditimpa.
public static class AudioBankBuilder
{
    public const string BankPath = "Assets/MazeRivals/Config/SoundBank.asset";
    const string BootstrapperPath = "Assets/Scenes/Bootstrapper.unity";
    const string PersistentName = "--- PERSISTENT ---";

    // Volume awal = kolom "Volume Unity" di Assets/Audio/MANIFEST_*.md (jingle = 1, UI = -9 dB, loop = -12 dB, dst.).
    static readonly Dictionary<SfxId, float> Volumes = new Dictionary<SfxId, float>
    {
        { SfxId.BallRollLoop, 0.46f }, { SfxId.BallWall, 1.00f }, { SfxId.BallBumper, 0.82f }, { SfxId.BallBoost, 0.96f },
        { SfxId.BallFall, 0.70f }, { SfxId.LifeLost, 0.48f }, { SfxId.BallFinish, 1.00f }, { SfxId.BallRespawn, 0.47f },
        { SfxId.TableTrap, 0.87f }, { SfxId.TableWarning, 0.56f }, { SfxId.TablePunishLock, 0.72f },
        { SfxId.TablePunishReverse, 0.73f }, { SfxId.TablePunishEnd, 0.54f }, { SfxId.TableTiltLoop, 0.61f },
        { SfxId.RoundWin, 1.00f }, { SfxId.RoundLose, 0.67f }, { SfxId.RoundTick, 1.00f }, { SfxId.RoundTickUrgent, 1.00f },
        { SfxId.RoundStart, 1.00f }, { SfxId.RoundSwap, 0.66f }, { SfxId.MatchWin, 1.00f }, { SfxId.MatchDraw, 0.93f },
        { SfxId.UiMove, 0.54f }, { SfxId.UiConfirm, 0.38f }, { SfxId.UiBack, 0.40f }, { SfxId.UiDenied, 0.37f },
        { SfxId.UiPauseOpen, 0.33f }, { SfxId.UiPauseClose, 0.33f }, { SfxId.CatLockin, 0.43f },
        { SfxId.ZoneBoostpad, 0.69f }, { SfxId.ZoneSticky, 0.74f }, { SfxId.ZoneSlippery, 0.43f }, { SfxId.ZoneFanLoop, 0.53f },
        { SfxId.AmbKitchenLoop, 0.61f }, { SfxId.AmbTick, 0.85f }, { SfxId.AmbBubble, 0.30f },
    };

    static readonly Dictionary<MusicId, string> MusicFiles = new Dictionary<MusicId, string>
    {
        { MusicId.Menu, "mus_menu_loop" },
        { MusicId.Game, "mus_game_loop" },
        { MusicId.GameIntense, "mus_game_loop_intense" },
    };

    static readonly Dictionary<MusicId, float> MusicVolumes = new Dictionary<MusicId, float>
    {
        { MusicId.Menu, 0.59f }, { MusicId.Game, 0.60f }, { MusicId.GameIntense, 0.53f },
    };

    // Suara yang di-pitch acak ±10% (tahan variasi); suara bernada (jingle) tidak.
    static readonly HashSet<SfxId> PitchVaried = new HashSet<SfxId>
    {
        SfxId.BallWall, SfxId.BallBumper, SfxId.UiMove, SfxId.ZoneSticky, SfxId.ZoneSlippery, SfxId.AmbTick, SfxId.AmbBubble,
    };

    [MenuItem("Tools/Maze Rivals/Audio/Build Sound Bank", priority = 81)]
    public static void BuildFromMenu() => Build();

    public static SoundBank Build()
    {
        AudioImportSettings.ApplyAll();

        SoundBank bank = AssetDatabase.LoadAssetAtPath<SoundBank>(BankPath);
        if (bank == null)
        {
            bank = ScriptableObject.CreateInstance<SoundBank>();
            AssetDatabase.CreateAsset(bank, BankPath);
        }

        var missing = new List<string>();
        int added = 0;
        int updated = 0;

        foreach (SfxId id in System.Enum.GetValues(typeof(SfxId)))
        {
            if (id == SfxId.None) continue;

            string key = SnakeCase(id.ToString());
            AudioClip[] clips = FindClips("sfx_" + key);
            if (clips.Length == 0) missing.Add("sfx_" + key);

            SoundBank.Entry entry = bank.entries.Find(e => e != null && e.id == id);
            if (entry == null)
            {
                entry = NewEntry(id);
                bank.entries.Add(entry);
                added++;
            }
            else
            {
                updated++;
            }
            entry.clips = clips;
        }

        foreach (var kv in MusicFiles)
        {
            AudioClip clip = FindClips(kv.Value).FirstOrDefault();
            if (clip == null) missing.Add(kv.Value);

            SoundBank.MusicEntry entry = bank.music.Find(m => m != null && m.id == kv.Key);
            if (entry == null)
            {
                entry = new SoundBank.MusicEntry { id = kv.Key, volume = MusicVolumes[kv.Key] };
                bank.music.Add(entry);
            }
            entry.clip = clip;
        }

        int catVoices = AssignCatVoices(missing);

        bank.entries.Sort((a, b) => ((int)a.id).CompareTo((int)b.id));
        EditorUtility.SetDirty(bank);
        AssetDatabase.SaveAssets();

        Debug.Log("Sound Bank: " + added + " ID baru, " + updated + " diperbarui, " + catVoices + " suara kucing terpasang." +
            (missing.Count > 0 ? "\nFile tidak ditemukan:\n- " + string.Join("\n- ", missing) : "") +
            "\n" + BankPath);
        return bank;
    }

    static SoundBank.Entry NewEntry(SfxId id)
    {
        string name = id.ToString();
        bool loop = name.EndsWith("Loop");
        bool ui = name.StartsWith("Ui") || id == SfxId.CatLockin;

        var e = new SoundBank.Entry
        {
            id = id,
            volume = Volumes.TryGetValue(id, out float v) ? v : 1f,
            bus = loop ? SoundBus.Loop : (ui ? SoundBus.Ui : SoundBus.Sfx),
            pitchRange = PitchVaried.Contains(id) ? new Vector2(0.9f, 1.1f) : Vector2.one,
            maxVoices = loop ? 1 : 2,
            cooldown = 0.05f,
        };

        switch (id)
        {
            case SfxId.BallWall: e.cooldown = 0.06f; e.maxVoices = 3; break;
            case SfxId.BallBumper: e.cooldown = 0.08f; e.maxVoices = 3; break;
            case SfxId.UiMove: e.cooldown = 0.03f; break;
            case SfxId.RoundTick: case SfxId.RoundTickUrgent: e.cooldown = 0f; break;
            case SfxId.TableWarning: e.cooldown = 0.15f; break;
            case SfxId.ZoneBoostpad: case SfxId.ZoneSticky: case SfxId.ZoneSlippery: e.cooldown = 0.25f; break;
            case SfxId.AmbTick: case SfxId.AmbBubble: e.cooldown = 0.1f; break;
        }
        return e;
    }

    // sfx_<key>.wav atau sfx_<key>_NN.wav (varian). File seperti sfx_<key>_b (versi alternatif) tidak ikut.
    static AudioClip[] FindClips(string stem)
    {
        var rx = new Regex("^" + Regex.Escape(stem) + "(_\\d+)?$");
        return AssetDatabase.FindAssets(stem + " t:AudioClip", new[] { AudioImportSettings.AudioRoot })
            .Select(AssetDatabase.GUIDToAssetPath)
            .Where(p => rx.IsMatch(System.IO.Path.GetFileNameWithoutExtension(p)))
            .OrderBy(p => p)
            .Select(AssetDatabase.LoadAssetAtPath<AudioClip>)
            .ToArray();
    }

    static string SnakeCase(string pascal) => Regex.Replace(pascal, "(?<!^)([A-Z])", "_$1").ToLowerInvariant();

    // sfx_cat_<id>_happy / _panic -> CatDefinition.voiceHappy / voicePanic
    static int AssignCatVoices(List<string> missing)
    {
        int count = 0;
        foreach (string guid in AssetDatabase.FindAssets("t:CatDefinition"))
        {
            var cat = AssetDatabase.LoadAssetAtPath<CatDefinition>(AssetDatabase.GUIDToAssetPath(guid));
            if (cat == null || string.IsNullOrEmpty(cat.id)) continue;

            AudioClip happy = FindClips("sfx_cat_" + cat.id + "_happy").FirstOrDefault();
            AudioClip panic = FindClips("sfx_cat_" + cat.id + "_panic").FirstOrDefault();
            if (happy == null) missing.Add("sfx_cat_" + cat.id + "_happy");
            if (panic == null) missing.Add("sfx_cat_" + cat.id + "_panic");

            cat.voiceHappy = happy;
            cat.voicePanic = panic;
            EditorUtility.SetDirty(cat);
            if (happy != null) count++;
            if (panic != null) count++;
        }
        return count;
    }

    // ================================================================
    // Pemasangan AudioManager
    // ================================================================

    // Dipakai Rebuild Bootstrapper: menambahkan AudioManager sebagai anak root persisten.
    public static void AddAudioManager(Transform persistRoot)
    {
        SoundBank bank = AssetDatabase.LoadAssetAtPath<SoundBank>(BankPath) ?? Build();
        EnsureManager(persistRoot, bank);
    }

    static AudioManager EnsureManager(Transform persistRoot, SoundBank bank)
    {
        var manager = persistRoot.GetComponentInChildren<AudioManager>(true);
        if (manager == null)
        {
            var go = new GameObject("AudioManager");
            go.transform.SetParent(persistRoot, false);
            manager = go.AddComponent<AudioManager>();
        }

        var so = new SerializedObject(manager);
        so.FindProperty("bank").objectReferenceValue = bank;
        so.ApplyModifiedPropertiesWithoutUndo();
        return manager;
    }

    [MenuItem("Tools/Maze Rivals/Audio/Add Audio Manager to Bootstrapper", priority = 82)]
    static void AddToBootstrapperScene()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Audio Manager", "Hentikan Play Mode dulu.", "OK");
            return;
        }

        if (!System.IO.File.Exists(BootstrapperPath))
        {
            EditorUtility.DisplayDialog("Audio Manager", "Bootstrapper scene belum ada. Jalankan Build All dulu.", "OK");
            return;
        }

        SoundBank bank = AssetDatabase.LoadAssetAtPath<SoundBank>(BankPath) ?? Build();

        var scene = EditorSceneManager.GetSceneByPath(BootstrapperPath);
        bool wasOpen = scene.isLoaded;
        if (!wasOpen) scene = EditorSceneManager.OpenScene(BootstrapperPath, OpenSceneMode.Additive);

        try
        {
            GameObject root = scene.GetRootGameObjects().FirstOrDefault(g => g.name == PersistentName);
            if (root == null)
            {
                EditorUtility.DisplayDialog("Audio Manager", "Root '" + PersistentName + "' tidak ditemukan di Bootstrapper. Jalankan Rebuild Bootstrapper.", "OK");
                return;
            }

            bool existed = root.GetComponentInChildren<AudioManager>(true) != null;
            EnsureManager(root.transform, bank);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("AudioManager " + (existed ? "diperbarui" : "ditambahkan") + " di Bootstrapper.");
        }
        finally
        {
            if (!wasOpen) EditorSceneManager.CloseScene(scene, true);
        }
    }
}
