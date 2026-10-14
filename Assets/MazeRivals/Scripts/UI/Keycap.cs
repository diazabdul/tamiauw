using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Satu keycap UI: berisi teks (huruf tombol) atau ikon (panah, tombol controller). Hanya salah satu yang tampil.
public class Keycap : MonoBehaviour
{
    [SerializeField] TMP_Text label;
    [SerializeField] Image icon;

    public void SetText(string text)
    {
        if (label != null)
        {
            label.text = text;
            label.gameObject.SetActive(true);
        }
        if (icon != null) icon.gameObject.SetActive(false);
    }

    public void SetIcon(Sprite sprite)
    {
        if (sprite == null || icon == null) return;
        icon.sprite = sprite;
        icon.gameObject.SetActive(true);
        if (label != null) label.gameObject.SetActive(false);
    }
}
