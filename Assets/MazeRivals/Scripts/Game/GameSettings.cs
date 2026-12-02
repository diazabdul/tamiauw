using UnityEngine;

// Pengaturan pemain yang disimpan di PlayerPrefs: nama, sensitivitas, layar penuh. Volume ada di AudioManager.
public static class GameSettings
{
    const string P = "settings.";
    public const int MaxNameLength = 10;
    public const float MinSensitivity = 0.5f;
    public const float MaxSensitivity = 2f;

    static float _sensA = -1f, _sensB = -1f;

    public static string GetName(bool playerA)
    {
        string s = PlayerPrefs.GetString(P + (playerA ? "nameA" : "nameB"), "").Trim();
        return s.Length == 0 ? (playerA ? "Player A" : "Player B") : s;
    }

    public static string GetRawName(bool playerA) => PlayerPrefs.GetString(P + (playerA ? "nameA" : "nameB"), "");

    public static void SetName(bool playerA, string value)
    {
        value = (value ?? "").Trim();
        if (value.Length > MaxNameLength) value = value.Substring(0, MaxNameLength);
        PlayerPrefs.SetString(P + (playerA ? "nameA" : "nameB"), value);
    }

    public static float GetSensitivity(bool playerA)
    {
        if (playerA)
        {
            if (_sensA < 0f) _sensA = PlayerPrefs.GetFloat(P + "sensA", 1f);
            return _sensA;
        }
        if (_sensB < 0f) _sensB = PlayerPrefs.GetFloat(P + "sensB", 1f);
        return _sensB;
    }

    public static void SetSensitivity(bool playerA, float value)
    {
        value = Mathf.Clamp(Mathf.Round(value * 10f) / 10f, MinSensitivity, MaxSensitivity);
        if (playerA) _sensA = value; else _sensB = value;
        PlayerPrefs.SetFloat(P + (playerA ? "sensA" : "sensB"), value);
    }

    public static bool Fullscreen
    {
        get => PlayerPrefs.GetInt(P + "fullscreen", Screen.fullScreen ? 1 : 0) == 1;
        set
        {
            PlayerPrefs.SetInt(P + "fullscreen", value ? 1 : 0);
            ApplyDisplay();
        }
    }

    public static void ApplyDisplay()
    {
        if (!PlayerPrefs.HasKey(P + "fullscreen")) return;
        bool want = PlayerPrefs.GetInt(P + "fullscreen") == 1;
        if (Screen.fullScreen != want) Screen.fullScreen = want;
    }

    public static bool HowToPlaySeen
    {
        get => PlayerPrefs.GetInt(P + "howto", 0) == 1;
        set { PlayerPrefs.SetInt(P + "howto", value ? 1 : 0); }
    }

    // Tutorial per bagian: 1 = Basic Move (level 1-2), 2 = Obstacle (level 3-4).
    public static bool TutorialSeen(int part) => PlayerPrefs.GetInt(P + "tutorial" + part, 0) == 1;
    public static void SetTutorialSeen(int part) { PlayerPrefs.SetInt(P + "tutorial" + part, 1); PlayerPrefs.Save(); }

    // Alat dev untuk demo: kembalikan semua tutorial ke kondisi "belum pernah dilihat".
    public static void ResetTutorials()
    {
        for (int part = 1; part <= 9; part++) PlayerPrefs.DeleteKey(P + "tutorial" + part);
        PlayerPrefs.DeleteKey(P + "howto");
        PlayerPrefs.Save();
    }

    public static void ResetAll()
    {
        foreach (var k in new[] { "nameA", "nameB", "sensA", "sensB", "fullscreen" })
            PlayerPrefs.DeleteKey(P + k);
        _sensA = _sensB = -1f;
        var audio = AudioManager.Instance;
        if (audio != null)
        {
            audio.MasterVolume = 1f;
            foreach (SoundBus bus in System.Enum.GetValues(typeof(SoundBus))) audio.SetBusVolume(bus, 1f);
        }
        PlayerPrefs.Save();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot() => ApplyDisplay();
}
