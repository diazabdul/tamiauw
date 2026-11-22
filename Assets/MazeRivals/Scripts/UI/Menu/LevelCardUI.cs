using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Satu entri level di Level Select. Semua referensi opsional kecuali button.
// Tampilan (bingkai, foto papan, teks) disusun di prefab menu; skrip ini mengisi data dan sorotan kartu terpilih.
public class LevelCardUI : MonoBehaviour
{
    [SerializeField] Button button;
    [SerializeField] TMP_Text nameText;
    [SerializeField] TMP_Text infoText;
    [Tooltip("Bingkai thumbnail (berfungsi sebagai mask).")]
    [SerializeField] Image thumbnail;
    [Tooltip("Foto papan level; di dalam thumbnail.")]
    [SerializeField] Image photo;
    [SerializeField] CanvasGroup group;
    [SerializeField] float selectedScale = 1.06f;
    [SerializeField] float idleScale = 0.95f;
    [SerializeField] float idleAlpha = 0.78f;

    public Button Button => button;
    public LevelData Level { get; private set; }

    public void Setup(LevelData level, float roundDuration)
    {
        Level = level;
        if (nameText != null) nameText.text = level.levelName;
        if (infoText != null)
        {
            string d = LevelDisplay.Difficulty(level);
            infoText.text = (d.Length > 0 ? d + "  |  " : "") + LevelDisplay.SkillLabel(level);
        }
        bool hasPhoto = level.thumbnail != null;
        if (photo != null) { photo.sprite = level.thumbnail; photo.enabled = hasPhoto; }
        if (thumbnail != null && photo != null) thumbnail.enabled = true;
        else if (thumbnail != null) thumbnail.enabled = false;
    }

    public void Refresh(bool selected)
    {
        transform.localScale = Vector3.one * (selected ? selectedScale : idleScale);
        if (group != null) group.alpha = selected ? 1f : idleAlpha;
    }
}
