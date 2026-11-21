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
            string d = LevelDisplay.Difficulty(level);
            string diff = d.Length > 0 ? d + "  |  " : "";
            string text = diff + LevelDisplay.SkillLabel(level) + "  |  " + Mathf.RoundToInt(roundDuration) + " sec";
            if (LevelRecords.TryGet(level.levelName, out float best)) text += "\nBEST " + LevelDisplay.FormatTime(best);
            infoText.text = text;
        }
        if (thumbnail != null) thumbnail.enabled = false;
    }
}
