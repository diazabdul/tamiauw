// Teks tampilan level (bahasa Inggris). Tingkat kesulitan dibaca dari kata pertama deskripsi LevelData
// ("Easy." / "Hard."; "Mudah." / "Sulit." dari data lama tetap dikenali).
public static class LevelDisplay
{
    public static string Difficulty(LevelData level)
    {
        if (level == null || string.IsNullOrEmpty(level.description)) return "";
        int dot = level.description.IndexOf('.');
        string first = dot > 0 ? level.description.Substring(0, dot).Trim() : "";
        if (first == "Easy" || first == "Mudah") return "EASY";
        if (first == "Hard" || first == "Sulit") return "HARD";
        return "";
    }

    public static string SkillLabel(LevelData level) => level != null && level.skillsEnabled ? "SKILLS ON" : "NO SKILLS";

    public static string FormatTime(float seconds)
    {
        int m = (int)(seconds / 60f);
        float s = seconds - m * 60f;
        return m + ":" + s.ToString("00.0", System.Globalization.CultureInfo.InvariantCulture);
    }
}
