using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Satu kolom hasil di layar Match Results: potret, plat nama, jumlah ronde menang, dan finish tercepat.
// Kolom pemenang tampil besar (360), kolom lain kecil (260) dan sedikit redup.
public class ResultColumnUI : MonoBehaviour
{
    [SerializeField] LayoutElement portraitArea;
    [SerializeField] LayoutElement discBox;
    [SerializeField] Image portraitDisc;
    [SerializeField] Image portrait;
    [SerializeField] TMP_Text nickname;
    [SerializeField] Graphic[] accentTargets;
    [SerializeField] TMP_Text roundsCount;
    [SerializeField] TMP_Text roundsLabel;
    [SerializeField] GameObject bestFinishRow;
    [SerializeField] TMP_Text bestFinishText;
    [SerializeField] CanvasGroup group;

    const float BigDisc = 360f;
    const float SmallDisc = 260f;
    const float NameTagHeight = 34f; // plat nama menjulur di bawah lingkaran

    // bestFinish negatif = belum pernah finish (baris disembunyikan).
    public void Apply(PlayerSlot slot, CatExpression expression, int rounds, float bestFinish, bool big, float alpha)
    {
        Color accent = slot != null && slot.cat != null ? slot.cat.accentColor : Color.white;

        float disc = big ? BigDisc : SmallDisc;
        if (discBox != null) { discBox.preferredWidth = disc; discBox.preferredHeight = disc; }
        if (portraitArea != null) { portraitArea.preferredWidth = disc; portraitArea.preferredHeight = disc + NameTagHeight; }

        if (nickname != null)
        {
            if (slot != null && !string.IsNullOrWhiteSpace(slot.nickname)) nickname.text = slot.nickname.Trim();
            nickname.fontSize = big ? 34f : 26f;
        }

        if (portraitDisc != null) portraitDisc.color = accent;
        if (accentTargets != null)
            foreach (Graphic g in accentTargets)
                if (g != null) g.color = accent;

        Sprite face = slot != null && slot.cat != null ? slot.cat.Portrait(expression) : null;
        if (portrait != null)
        {
            portrait.enabled = face != null;
            if (face != null) portrait.sprite = face;
        }

        if (roundsCount != null) roundsCount.text = rounds.ToString();
        if (roundsLabel != null) roundsLabel.text = rounds == 1 ? "round" : "rounds";

        bool hasFinish = bestFinish >= 0f;
        if (bestFinishRow != null) bestFinishRow.SetActive(hasFinish);
        if (hasFinish && bestFinishText != null) bestFinishText.text = "Best finish " + FormatTime(bestFinish);

        if (group != null) group.alpha = alpha;
    }

    // m:ss.d, mis. 0:42.3
    public static string FormatTime(float seconds)
    {
        int minutes = (int)(seconds / 60f);
        float rest = seconds - minutes * 60f;
        return minutes + ":" + rest.ToString("00.0", CultureInfo.InvariantCulture);
    }
}
