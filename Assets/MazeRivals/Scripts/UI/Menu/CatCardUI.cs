using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Satu kartu kucing di Cat Select. Semua referensi opsional.
public class CatCardUI : MonoBehaviour
{
    [SerializeField] Image portrait;
    [Tooltip("Lingkaran di belakang potret, diwarnai aksen kucing.")]
    [SerializeField] Image portraitDisc;
    [SerializeField] TMP_Text nameText;
    [SerializeField] Image statusBackground;
    [SerializeField] TMP_Text statusText;
    [Tooltip("Garis sorot saat kursor pemain ada di kartu ini.")]
    [SerializeField] Image highlight;

    static readonly Color ReadyColor = new Color32(0x2E, 0xD3, 0xA6, 0xFF);
    static readonly Color AvailableColor = Color.white;
    static readonly Color InkColor = new Color32(0x2B, 0x1E, 0x3F, 0xFF);

    public CatDefinition Cat { get; private set; }

    public void Setup(CatDefinition cat)
    {
        Cat = cat;
        if (nameText != null) nameText.text = cat.displayName;
        if (portraitDisc != null) portraitDisc.color = cat.accentColor;
        if (portrait != null)
        {
            Sprite s = cat.Portrait(CatExpression.Normal);
            portrait.sprite = s;
            portrait.enabled = s != null;
        }
    }

    // lockedBy: 0 = belum dipilih, 1 = P1, 2 = P2.
    public void SetState(bool p1Here, bool p2Here, int lockedBy, Color p1Color, Color p2Color)
    {
        string text;
        Color bg;

        if (lockedBy != 0)
        {
            text = "P" + lockedBy + " · READY";
            bg = ReadyColor;
        }
        else if (p1Here && p2Here)
        {
            text = "P1 · P2";
            bg = p1Color;
        }
        else if (p1Here || p2Here)
        {
            text = (p1Here ? "P1" : "P2") + " choosing";
            bg = p1Here ? p1Color : p2Color;
        }
        else
        {
            text = "Available";
            bg = AvailableColor;
        }

        if (statusText != null)
        {
            statusText.text = text;
            statusText.color = InkColor;
        }
        if (statusBackground != null) statusBackground.color = bg;

        if (highlight != null)
        {
            bool show = p1Here || p2Here;
            highlight.enabled = show;
            if (show) highlight.color = p1Here ? p1Color : p2Color;
        }
    }
}
