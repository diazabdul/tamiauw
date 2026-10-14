using UnityEditor;
using UnityEngine;

// Pengaturan impor untuk Assets/Audio. Efek dan loop pendek: PCM + Decompress On Load (tanpa jeda dan loop mulus).
// Musik: Vorbis + Streaming (hemat memori). File AUDISI_* (untuk didengarkan manusia) tidak disentuh.
public static class AudioImportSettings
{
    public const string AudioRoot = "Assets/Audio";

    [MenuItem("Tools/Maze Rivals/Audio/Apply Audio Import Settings", priority = 80)]
    static void ApplyFromMenu()
    {
        int changed = ApplyAll();
        Debug.Log("Audio Import Settings: " + changed + " file diperbarui.");
    }

    public static int ApplyAll()
    {
        int changed = 0;
        foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { AudioRoot }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (System.IO.Path.GetFileName(path).StartsWith("AUDISI")) continue;
            if (Apply(path)) changed++;
        }
        return changed;
    }

    static bool Apply(string path)
    {
        var importer = AssetImporter.GetAtPath(path) as AudioImporter;
        if (importer == null) return false;

        bool music = path.Contains("/music/");
        AudioImporterSampleSettings s = importer.defaultSampleSettings;

        AudioClipLoadType loadType = music ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
        AudioCompressionFormat format = music ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.PCM;
        bool preload = !music;

        bool same = s.loadType == loadType && s.compressionFormat == format
            && importer.preloadAudioData == preload && !importer.loadInBackground
            && (!music || Mathf.Approximately(s.quality, 0.7f));
        if (same) return false;

        s.loadType = loadType;
        s.compressionFormat = format;
        if (music) s.quality = 0.7f;
        importer.defaultSampleSettings = s;
        importer.preloadAudioData = preload;
        importer.loadInBackground = false;
        importer.SaveAndReimport();
        return true;
    }
}
