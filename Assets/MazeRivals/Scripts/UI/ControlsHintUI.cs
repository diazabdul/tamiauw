using TMPro;
using UnityEngine;

// Petunjuk kontrol satu pemain: label gerak (TILT/ROLL), tombol gerak, dan tombol skill.
// Mengikuti perangkat pemain itu: keyboard (tombol dibaca dari KeyboardPlayerInput) atau controller (ikon).
// Diperbarui lewat event InputProvider.DevicesChanged, jadi petunjuk ikut berganti kalau controller dicabut/dipasang di tengah match.
public class ControlsHintUI : MonoBehaviour
{
    [SerializeField] TMP_Text moveLabel;

    [Header("Keyboard: susunan T terbalik (atas, lalu kiri-bawah-kanan)")]
    [SerializeField] GameObject keyboardGroup;
    [SerializeField] Keycap keyUp;
    [SerializeField] Keycap keyLeft;
    [SerializeField] Keycap keyDown;
    [SerializeField] Keycap keyRight;

    [Header("Controller")]
    [SerializeField] GameObject controllerGroup;
    [SerializeField] Keycap controllerKey;

    [Header("Tombol skill")]
    [SerializeField] Keycap skillKey;

    [Header("Sprite")]
    [SerializeField] Sprite arrowUp;
    [SerializeField] Sprite arrowLeft;
    [SerializeField] Sprite arrowDown;
    [SerializeField] Sprite arrowRight;
    [SerializeField] Sprite gyroIcon;
    [SerializeField] Sprite joystickIcon;
    [SerializeField] Sprite skillButtonIcon;

    bool _applied;
    bool _playerA;
    bool _isTable;
    PlayerDevice _device;

    public void Apply(bool playerA, bool isTable)
    {
        _applied = true;
        _playerA = playerA;
        _isTable = isTable;
        Refresh();
    }

    void OnEnable()
    {
        InputProvider.DevicesChanged += OnDevicesChanged;
        OnDevicesChanged();
    }

    void OnDisable() => InputProvider.DevicesChanged -= OnDevicesChanged;

    // Dipanggil saat controller terhubung/terputus, dan sekali saat petunjuk diaktifkan.
    void OnDevicesChanged()
    {
        if (!_applied) return;
        if (CurrentDevice() != _device) Refresh();
    }

    PlayerDevice CurrentDevice()
    {
        InputProvider provider = InputProvider.Instance;
        return provider != null ? provider.GetDevice(_playerA) : PlayerDevice.Keyboard;
    }

    void Refresh()
    {
        _device = CurrentDevice();
        bool keyboard = _device == PlayerDevice.Keyboard;

        if (moveLabel != null) moveLabel.text = _isTable ? "TILT" : "ROLL";
        if (keyboardGroup != null) keyboardGroup.SetActive(keyboard);
        if (controllerGroup != null) controllerGroup.SetActive(!keyboard);

        if (keyboard) ApplyKeyboard();
        else ApplyController();

        // Level tanpa skill: sembunyikan tombol skill (dan grup pembungkusnya kalau namanya jelas skill).
        if (skillKey != null)
        {
            Transform p = skillKey.transform.parent;
            string n = p != null ? p.name.ToLowerInvariant() : "";
            bool wrapper = p != null && p != transform && (n.Contains("skill") || n.Contains("trap") || n.Contains("boost"));
            (wrapper ? p.gameObject : skillKey.gameObject).SetActive(SkillRules.Enabled);
        }
    }

    void ApplyKeyboard()
    {
        KeyboardPlayerInput kb = InputProvider.Instance != null ? InputProvider.Instance.GetKeyboard(_playerA) : null;

        // Tanpa konfigurasi (mis. uji scene tunggal): tombol bawaan masing-masing pemain.
        KeyCode up = kb != null ? kb.UpKey : (_playerA ? KeyCode.W : KeyCode.UpArrow);
        KeyCode left = kb != null ? kb.LeftKey : (_playerA ? KeyCode.A : KeyCode.LeftArrow);
        KeyCode down = kb != null ? kb.DownKey : (_playerA ? KeyCode.S : KeyCode.DownArrow);
        KeyCode right = kb != null ? kb.RightKey : (_playerA ? KeyCode.D : KeyCode.RightArrow);
        KeyCode skill = kb != null ? kb.SkillKey : (_playerA ? KeyCode.Q : KeyCode.RightShift);

        SetKey(keyUp, up);
        SetKey(keyLeft, left);
        SetKey(keyDown, down);
        SetKey(keyRight, right);
        SetKey(skillKey, skill);
    }

    void ApplyController()
    {
        // Meja dimiringkan dengan gyro, bola digerakkan dengan joystick.
        if (controllerKey != null) controllerKey.SetIcon(_isTable ? gyroIcon : joystickIcon);
        if (skillKey != null) skillKey.SetIcon(skillButtonIcon);
    }

    void SetKey(Keycap cap, KeyCode key)
    {
        if (cap == null) return;

        switch (key)
        {
            case KeyCode.UpArrow: cap.SetIcon(arrowUp); return;
            case KeyCode.LeftArrow: cap.SetIcon(arrowLeft); return;
            case KeyCode.DownArrow: cap.SetIcon(arrowDown); return;
            case KeyCode.RightArrow: cap.SetIcon(arrowRight); return;
        }

        cap.SetText(KeyName(key));
    }

    public static string KeyName(KeyCode key)
    {
        switch (key)
        {
            case KeyCode.LeftShift: return "L Shift";
            case KeyCode.RightShift: return "R Shift";
            case KeyCode.LeftControl: return "L Ctrl";
            case KeyCode.RightControl: return "R Ctrl";
            case KeyCode.LeftAlt: return "L Alt";
            case KeyCode.RightAlt: return "R Alt";
            case KeyCode.Return:
            case KeyCode.KeypadEnter: return "Enter";
            case KeyCode.Space: return "Space";
            case KeyCode.Escape: return "Esc";
        }

        string name = key.ToString();
        if (name.StartsWith("Alpha")) return name.Substring(5);
        if (name.StartsWith("Keypad")) return "Num " + name.Substring(6);
        return name;
    }
}
