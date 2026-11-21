using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Satu kartu peran di layar Swap Roles: nickname, potret kucing, peran, tujuan, dan petunjuk kontrol.
// Petunjuk kontrol mengikuti perangkat pemain (ControlsHintUI); label ikut peran.
public class RoleCardUI : MonoBehaviour
{
    [SerializeField] TMP_Text nickname;
    [SerializeField] Graphic[] accentTargets;
    [SerializeField] Image portraitDisc;
    [SerializeField] Image portrait;

    [Header("Peran")]
    [SerializeField] Image roleIcon;
    [SerializeField] TMP_Text roleText;
    [SerializeField] TMP_Text goalText;

    [Header("Petunjuk kontrol")]
    [SerializeField] GameObject controlsHint;
    [SerializeField] ControlsHintUI hints;
    [SerializeField] Image skillIcon;
    [SerializeField] TMP_Text skillLabel;

    [Header("Sprite peran dan skill")]
    [SerializeField] Sprite iconTable;
    [SerializeField] Sprite iconBall;
    [SerializeField] Sprite iconTrap;
    [SerializeField] Sprite iconBoost;

    public void Apply(PlayerSlot slot, bool isTable, bool isPlayerA)
    {
        Color accent = slot != null && slot.cat != null ? slot.cat.accentColor : Color.white;

        if (nickname != null && slot != null && !string.IsNullOrWhiteSpace(slot.nickname))
            nickname.text = slot.nickname.Trim();

        if (portraitDisc != null) portraitDisc.color = accent;
        if (accentTargets != null)
            foreach (Graphic g in accentTargets)
                if (g != null) g.color = accent;

        Sprite face = slot != null && slot.cat != null ? slot.cat.Portrait(CatExpression.Normal) : null;
        if (portrait != null)
        {
            portrait.enabled = face != null;
            if (face != null) portrait.sprite = face;
        }

        if (roleText != null) roleText.text = isTable ? "TABLE" : "BALL";
        if (roleIcon != null) roleIcon.sprite = isTable ? iconTable : iconBall;
        if (goalText != null)
            goalText.text = isTable ? "Tilt the table: make the ball fall" : "Guide the ball to the finish";

        if (hints != null) hints.Apply(isPlayerA, isTable);
        if (skillLabel != null) skillLabel.gameObject.SetActive(SkillRules.Enabled);
        if (skillIcon != null) skillIcon.gameObject.SetActive(SkillRules.Enabled);
        if (skillLabel != null) skillLabel.text = isTable ? "TRAP" : "BOOST";
        if (skillIcon != null)
        {
            skillIcon.sprite = isTable ? iconTrap : iconBoost;
            skillIcon.color = accent;
        }
    }

    public void SetControlsHintVisible(bool visible)
    {
        if (controlsHint != null) controlsHint.SetActive(visible);
    }
}
