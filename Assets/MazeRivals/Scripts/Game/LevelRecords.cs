using UnityEngine;

// Rekor waktu tercepat per level (detik), disimpan lokal lewat PlayerPrefs.
public static class LevelRecords
{
    static string Key(string levelName) => "best_time_" + levelName;

    public static bool TryGet(string levelName, out float seconds)
    {
        seconds = 0f;
        try
        {
            if (!PlayerPrefs.HasKey(Key(levelName))) return false;
            seconds = PlayerPrefs.GetFloat(Key(levelName));
            return seconds > 0f;
        }
        catch { return false; }
    }

    // Mengembalikan true kalau ini rekor baru.
    public static bool Submit(string levelName, float seconds)
    {
        if (string.IsNullOrEmpty(levelName) || seconds <= 0f) return false;
        try
        {
            if (PlayerPrefs.HasKey(Key(levelName)) && PlayerPrefs.GetFloat(Key(levelName)) <= seconds) return false;
            PlayerPrefs.SetFloat(Key(levelName), seconds);
            PlayerPrefs.Save();
            return true;
        }
        catch { return false; }
    }
}
