using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Satu kartu di layar Tutorial. Seluruh tampilan (thumbnail, teks, chip) disusun di prefab menu; skrip ini hanya
// menyalakan sorotan kartu terpilih dan mengisi status NEW / WATCHED.
public class TutorialCardUI : MonoBehaviour
{
    [Tooltip("1 = Basic Move (level 1-2), 2 = Obstacle (level 3-4).")]
    [SerializeField] int part = 1;
    [SerializeField] Button button;
    [SerializeField] Image highlight;
    [SerializeField] TMP_Text statusText;
    [SerializeField] Image statusBadge;
    [SerializeField] Color newColor = new Color32(255, 90, 138, 255);
    [SerializeField] Color watchedColor = new Color32(46, 211, 166, 255);

    public int Part => part;
    public Button Button => button;

    public void Refresh(bool selected)
    {
        if (highlight != null) highlight.gameObject.SetActive(selected);
        transform.localScale = Vector3.one * (selected ? 1.04f : 0.96f);

        bool seen = GameSettings.TutorialSeen(part);
        if (statusText != null) statusText.text = seen ? "WATCHED" : "NEW";
        if (statusBadge != null) statusBadge.color = seen ? watchedColor : newColor;
    }
}
