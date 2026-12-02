using TMPro;
using UnityEngine;

// Kumpulan sprite dan font UI Figma untuk overlay yang dibuat lewat kode (Settings, How to Play, tutorial).
// Asset Resources/UiSkin dibuat otomatis oleh Editor/UiSkinBuilder.
public class UiSkin : ScriptableObject
{
    public Sprite panelModal, button, badge, keycap, input, banner;
    public Sprite sliderTrack, sliderFill, sliderHandle, toggleTrack, toggleKnob;
    public Sprite iconTable, iconBall, iconTrap, iconBoost, iconFlag, iconTimer, iconPaw;
    public TMP_FontAsset displayFont, bodyFont;
}
