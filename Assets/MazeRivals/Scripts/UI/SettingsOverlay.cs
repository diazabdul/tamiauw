using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Layar Settings: nama pemain, sensitivitas, audio, layar penuh. Dibuka dari Home atau Pause.
// Tampilan ada di prefab Resources/UI/SettingsOverlay (edit langsung di Unity); skrip ini hanya mengisi nilai dan membaca input.
// Navigasi: atas/bawah pilih baris, kiri/kanan ubah nilai, konfirmasi untuk nama/toggle/tombol, Back untuk menutup.
public class SettingsOverlay : MonoBehaviour
{
    const string ResourcePath = "UI/SettingsOverlay";
    const float FillWidth = 372f;   // lebar isi slider (harus sama dengan OverlayPrefabBuilder)

    static SettingsOverlay _inst;
    public static int LastCloseFrame = -10;
    public static bool IsOpen => _inst != null && _inst.gameObject.activeSelf;

    public static void Open(Action onClose = null)
    {
        if (_inst == null)
        {
            var prefab = Resources.Load<SettingsOverlay>(ResourcePath);
            if (prefab == null)
            {
                Debug.LogError("Prefab Settings tidak ditemukan. Jalankan Tools > Maze Rivals > Buat Prefab Overlay (Settings, How to Play).");
                onClose?.Invoke();
                return;
            }
            _inst = Instantiate(prefab);
            _inst.name = "SettingsOverlay";
        }
        _inst.Show(onClose);
    }

    public enum Field { NameA, SensA, NameB, SensB, Music, Sfx, Master, Fullscreen, Reset, Back, ResetTutorial }  // ResetTutorial di akhir agar indeks enum di prefab lama tidak bergeser

    [Serializable]
    public class Row
    {
        public Field field;
        public Image highlight;
        public TMP_Text valueText;
        public Image fill;              // hanya slider
        public RectTransform handle;    // hanya slider
        public Image toggle;            // hanya toggle
        public RectTransform knob;      // hanya toggle
    }

    [SerializeField] Row[] rows;

    int _index;
    int _openFrame;
    Action _onClose;
    bool _editing;
    bool _editA;
    string _buffer = "";

    void Show(Action onClose)
    {
        _onClose = onClose;
        _openFrame = Time.frameCount;
        _editing = false;
        _index = 0;
        gameObject.SetActive(true);
        Refresh();
        Sfx.Play(SfxId.UiPauseOpen);
    }

    void Close()
    {
        PlayerPrefs.Save();
        gameObject.SetActive(false);
        LastCloseFrame = Time.frameCount;
        Sfx.Play(SfxId.UiPauseClose);
        var cb = _onClose;
        _onClose = null;
        cb?.Invoke();
    }

    // ---------- perilaku tiap baris ----------

    string Value(Field f)
    {
        switch (f)
        {
            case Field.NameA: return _editing && _editA ? _buffer + "_" : GameSettings.GetName(true);
            case Field.NameB: return _editing && !_editA ? _buffer + "_" : GameSettings.GetName(false);
            case Field.SensA: return GameSettings.GetSensitivity(true).ToString("0.0") + "x";
            case Field.SensB: return GameSettings.GetSensitivity(false).ToString("0.0") + "x";
            case Field.Music: return Pct(Bus(SoundBus.Music));
            case Field.Sfx: return Pct(Bus(SoundBus.Sfx));
            case Field.Master: return Pct(Master());
            case Field.Fullscreen: return GameSettings.Fullscreen ? "ON" : "OFF";
            default: return "";
        }
    }

    float Slider(Field f)
    {
        switch (f)
        {
            case Field.SensA: return Mathf.InverseLerp(GameSettings.MinSensitivity, GameSettings.MaxSensitivity, GameSettings.GetSensitivity(true));
            case Field.SensB: return Mathf.InverseLerp(GameSettings.MinSensitivity, GameSettings.MaxSensitivity, GameSettings.GetSensitivity(false));
            case Field.Music: return Bus(SoundBus.Music);
            case Field.Sfx: return Bus(SoundBus.Sfx);
            default: return Master();
        }
    }

    void Adjust(Field f, int d)
    {
        switch (f)
        {
            case Field.SensA: GameSettings.SetSensitivity(true, GameSettings.GetSensitivity(true) + d * 0.1f); break;
            case Field.SensB: GameSettings.SetSensitivity(false, GameSettings.GetSensitivity(false) + d * 0.1f); break;
            case Field.Music: SetBus(d, SoundBus.Music); break;
            case Field.Sfx: SetBus(d, SoundBus.Sfx, SoundBus.Ui, SoundBus.Loop); Sfx.Play(SfxId.UiMove); break;
            case Field.Master:
                var a = AudioManager.Instance;
                if (a != null) a.MasterVolume = Mathf.Clamp01(a.MasterVolume + d * 0.1f);
                break;
            case Field.Fullscreen: GameSettings.Fullscreen = !GameSettings.Fullscreen; break;
            default: return;
        }
        Sfx.Play(SfxId.UiMove);
    }

    bool Confirm(Field f)
    {
        switch (f)
        {
            case Field.NameA: BeginEdit(true); return true;
            case Field.NameB: BeginEdit(false); return true;
            case Field.Fullscreen: GameSettings.Fullscreen = !GameSettings.Fullscreen; return true;
            case Field.Reset: GameSettings.ResetAll(); GameSettings.ApplyDisplay(); return true;
            case Field.Back: Close(); return true;
            case Field.ResetTutorial: GameSettings.ResetTutorials(); FlashResetTutorial(); return true;
            default: return false;
        }
    }

    // Umpan balik singkat di tombol Reset Tutorial (DEV).
    Coroutine _flash;
    void FlashResetTutorial()
    {
        if (_flash != null) StopCoroutine(_flash);
        _flash = StartCoroutine(FlashRoutine());
    }

    System.Collections.IEnumerator FlashRoutine()
    {
        TMP_Text label = null;
        foreach (var r in rows)
            if (r.field == Field.ResetTutorial && r.highlight != null) label = r.highlight.GetComponentInChildren<TMP_Text>(true);
        if (label == null) yield break;
        string original = ResetTutorialLabel;
        label.text = "TUTORIAL RESET!";
        yield return new WaitForSecondsRealtime(1.5f);
        label.text = original;
        _flash = null;
    }

    const string ResetTutorialLabel = "RESET TUTORIAL (DEV)";

    static float Bus(SoundBus b) => AudioManager.Instance != null ? AudioManager.Instance.GetBusVolume(b) : 1f;
    static float Master() => AudioManager.Instance != null ? AudioManager.Instance.MasterVolume : 1f;
    static string Pct(float v) => Mathf.RoundToInt(v * 100f) + "%";
    static void SetBus(int d, params SoundBus[] buses)
    {
        var a = AudioManager.Instance;
        if (a == null) return;
        float v = Mathf.Clamp01(Mathf.Round((a.GetBusVolume(buses[0]) + d * 0.1f) * 10f) / 10f);
        foreach (var b in buses) a.SetBusVolume(b, v);
    }

    // ---------- tampilan ----------

    void Refresh()
    {
        if (rows == null) return;
        for (int i = 0; i < rows.Length; i++)
        {
            var r = rows[i];
            if (r.highlight != null)
            {
                var c = r.highlight.color;
                c.a = i == _index ? 0.85f : 0f;
                r.highlight.color = c;
            }
            if (r.valueText != null) r.valueText.text = Value(r.field);
            if (r.fill != null)
            {
                float f = Mathf.Clamp01(Slider(r.field));
                r.fill.rectTransform.sizeDelta = new Vector2(Mathf.Max(12f, FillWidth * f), r.fill.rectTransform.sizeDelta.y);
                if (r.handle != null) r.handle.anchoredPosition = new Vector2(-FillWidth * 0.5f + FillWidth * f, 0f);
            }
            if (r.toggle != null)
            {
                bool on = GameSettings.Fullscreen;
                r.toggle.color = on ? UiKit.Success : UiKit.Track;
                if (r.knob != null) r.knob.anchoredPosition = new Vector2(on ? 22f : -22f, 0f);
            }
        }
    }

    // ---------- edit nama ----------

    void BeginEdit(bool playerA)
    {
        _editing = true;
        _editA = playerA;
        _buffer = GameSettings.GetRawName(playerA);
        Input.ResetInputAxes();
    }

    void EndEdit(bool save)
    {
        if (save) GameSettings.SetName(_editA, _buffer);
        _editing = false;
        Refresh();
    }

    void Update()
    {
        if (rows == null || rows.Length == 0 || Time.frameCount == _openFrame) return;

        if (_editing)
        {
            foreach (char c in Input.inputString)
            {
                if (c == '\b') { if (_buffer.Length > 0) _buffer = _buffer.Substring(0, _buffer.Length - 1); }
                else if (c == '\n' || c == '\r') { EndEdit(true); return; }
                else if (!char.IsControl(c) && _buffer.Length < GameSettings.MaxNameLength) _buffer += c;
            }
            if (Input.GetKeyDown(KeyCode.Escape)) { EndEdit(false); return; }
            Refresh();
            return;
        }

        var provider = InputProvider.Instance;
        IMenuInput input = provider != null ? provider.MenuAny : null;
        if (input == null) return;

        if (input.BackPressed) { Close(); return; }

        int v = -input.VerticalStep;
        if (v != 0)
        {
            _index = ((_index + v) % rows.Length + rows.Length) % rows.Length;
            Sfx.Play(SfxId.UiMove);
        }
        var row = rows[_index];
        int h = input.HorizontalStep;
        if (h != 0) Adjust(row.field, h);
        if (input.ConfirmPressed && Confirm(row.field)) Sfx.Play(SfxId.UiConfirm);
        if (this != null && gameObject.activeSelf) Refresh();
    }
}
