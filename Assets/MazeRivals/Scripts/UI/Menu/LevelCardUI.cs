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
        if (infoText != null) infoText.text = Mathf.RoundToInt(roundDuration) + " s per round";
        if (thumbnail != null) thumbnail.enabled = false;
    }
}
