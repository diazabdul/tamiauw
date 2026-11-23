using TMPro;
using UnityEngine;

// Referensi tampilan intro ronde (hitung mundur 3-2-1-GO dan banner level). Prefab: Resources/UI/RoundIntro.
// Font, ukuran, material outline, dan posisi diedit langsung di prefab; RoundIntro hanya mengatur isi teks, warna angka, dan animasi.
public class RoundIntroUI : MonoBehaviour
{
    [SerializeField] TMP_Text count;
    [SerializeField] RectTransform banner;
    [SerializeField] CanvasGroup bannerGroup;
    [SerializeField] TMP_Text title;
    [SerializeField] TMP_Text sub;

    public TMP_Text Count => count;
    public RectTransform Banner => banner;
    public CanvasGroup BannerGroup => bannerGroup;
    public TMP_Text Title => title;
    public TMP_Text Sub => sub;
}
