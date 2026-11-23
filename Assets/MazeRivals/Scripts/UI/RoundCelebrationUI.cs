using TMPro;
using UnityEngine;

// Referensi tampilan banner selebrasi (ronde dan akhir match). Prefab: Resources/UI/RoundCelebration.
// Font, ukuran, warna band, dan posisi diedit langsung di prefab; RoundCelebration hanya mengatur isi teks, warna nama, dan animasi.
public class RoundCelebrationUI : MonoBehaviour
{
    [SerializeField] RectTransform banner;
    [SerializeField] CanvasGroup group;
    [SerializeField] TMP_Text headline;
    [SerializeField] TMP_Text sub;

    public RectTransform Banner => banner;
    public CanvasGroup Group => group;
    public TMP_Text Headline => headline;
    public TMP_Text Sub => sub;
}
