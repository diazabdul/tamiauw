using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Satu entri level di Level Select. Semua referensi opsional kecuali button.
public class LevelCardUI : MonoBehaviour
{
    [SerializeField] Button button;
    [SerializeField] TMP_Text nameText;
    [SerializeField] TMP_Text infoText;
    [Tooltip("Thumbnail (fase 2). Disembunyikan kalau LevelData belum punya gambar.")]
    [SerializeField] Image thumbnail;

    public Button Button => button;

    public void Setup(LevelData level, float roundDuration)
    {
        if (nameText != null) nameText.text = level.levelName;
        if (infoText != null)
        {
            // Tingkat kesulitan diambil dari kata pertama deskripsi ("Mudah." / "Sulit.").
            string diff = "";
            if (!string.IsNullOrEmpty(level.description))
            {
                int dot = level.description.IndexOf('.');
                string first = dot > 0 ? level.description.Substring(0, dot) : "";
                if (first == "Mudah" || first == "Sulit") diff = first + "  |  ";
            }
            string skill = level.skillsEnabled ? "Skill aktif" : "Tanpa skill";
            string text = diff + skill + "  |  " + Mathf.RoundToInt(roundDuration) + " s per ronde";
            if (LevelRecords.TryGet(level.levelName, out float best)) text += "\nRekor: " + best.ToString("F1") + " s";
            infoText.text = text;
        }
        if (thumbnail != null) thumbnail.enabled = false;
    }
}
