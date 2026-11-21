using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Layar Settings (dibuat lewat kode): nama pemain, sensitivitas, audio, layar penuh. Dibuka dari Home atau Pause.
// Navigasi: atas/bawah pilih baris, kiri/kanan ubah nilai, konfirmasi untuk nama/toggle/tombol, Back untuk menutup.
public class SettingsOverlay : MonoBehaviour
{
    static SettingsOverlay _inst;
    public static int LastCloseFrame = -10;
    public static bool IsOpen => _inst != null && _inst._canvas != null && _inst._canvas.gameObject.activeSelf;

    public static void Open(Action onClose = null)
    {
        if (_inst == null)
        {
            var go = new GameObject("SettingsOverlay");
            _inst = go.AddComponent<SettingsOverlay>();
            _inst.Build();
        }
        _inst.Show(onClose);
    }

    enum Kind { Input, Slider, Toggle, Button }

    class Row
    {
        public string label;
        public bool header;
        public Func<string> value;
        public Func<float> slider;     // 0..1 untuk track; null = tanpa track
        public Action<int> adjust;     // kiri/kanan
        public Action confirm;
        public Color accent;
        public Image highlight;
        public TMP_Text valueText;
        public Image fill, toggle;
        public RectTransform handle, knob;
        public Kind kind;
    }

    Canvas _canvas;
    readonly List<Row> _rows = new List<Row>();
    int _index;
    int _openFrame;
    Action _onClose;
    bool _editing;
    bool _editA;
    string _buffer = "";

    const float TrackW = 380f;

    void Build()
    {
        _canvas = UiKit.NewCanvas("SettingsCanvas", 900, transform);
        var dim = UiKit.Fill(_canvas.transform, "Scrim", new Color(UiKit.Night.r, UiKit.Night.g, UiKit.Night.b, 0.7f), new Vector2(4000, 3000), Vector2.zero, false);
        dim.raycastTarget = true;

        var panel = UiKit.Panel(_canvas.transform, "Panel", new Vector2(1180, 1020), Vector2.zero, UiKit.Cream);
        UiKit.Text(panel, "Title", "SETTINGS", 92, UiKit.Ink, new Vector2(900, 110), new Vector2(0, 405), TextAlignmentOptions.Center, false, true);

        AddHeader("PLAYER A", UiKit.Orange);
        AddRow("Nickname", () => _editing && _editA ? _buffer + "_" : GameSettings.GetName(true), null, null, () => BeginEdit(true), Kind.Input);
        AddRow("Sensitivity", () => GameSettings.GetSensitivity(true).ToString("0.0") + "x",
               () => Mathf.InverseLerp(GameSettings.MinSensitivity, GameSettings.MaxSensitivity, GameSettings.GetSensitivity(true)),
               d => GameSettings.SetSensitivity(true, GameSettings.GetSensitivity(true) + d * 0.1f), null, Kind.Slider, UiKit.Orange);
        AddHeader("PLAYER B", UiKit.Pink);
        AddRow("Nickname", () => _editing && !_editA ? _buffer + "_" : GameSettings.GetName(false), null, null, () => BeginEdit(false), Kind.Input);
        AddRow("Sensitivity", () => GameSettings.GetSensitivity(false).ToString("0.0") + "x",
               () => Mathf.InverseLerp(GameSettings.MinSensitivity, GameSettings.MaxSensitivity, GameSettings.GetSensitivity(false)),
               d => GameSettings.SetSensitivity(false, GameSettings.GetSensitivity(false) + d * 0.1f), null, Kind.Slider, UiKit.Pink);
        AddHeader("AUDIO & DISPLAY", UiKit.Sky);
        AddRow("Music", () => Pct(Bus(SoundBus.Music)), () => Bus(SoundBus.Music), d => SetBus(d, SoundBus.Music), null, Kind.Slider, UiKit.Sky);
        AddRow("Sound FX", () => Pct(Bus(SoundBus.Sfx)), () => Bus(SoundBus.Sfx), d => { SetBus(d, SoundBus.Sfx, SoundBus.Ui, SoundBus.Loop); Sfx.Play(SfxId.UiMove); }, null, Kind.Slider, UiKit.Sky);
        AddRow("Master", () => Pct(Master()), Master, d => { var a = AudioManager.Instance; if (a != null) a.MasterVolume = Mathf.Clamp01(a.MasterVolume + d * 0.1f); }, null, Kind.Slider, UiKit.Sky);
        AddRow("Fullscreen", () => GameSettings.Fullscreen ? "ON" : "OFF", null, d => GameSettings.Fullscreen = !GameSettings.Fullscreen, () => GameSettings.Fullscreen = !GameSettings.Fullscreen, Kind.Toggle);
        AddRow("Reset to default", () => "", null, null, ResetAll, Kind.Button, UiKit.Pink);
        AddRow("Back", () => "", null, null, Close, Kind.Button, UiKit.Success);

        float y = 345f;
        foreach (var r in _rows)
        {
            float h = r.header ? 52f : r.kind == Kind.Button ? 60f : 54f;
            y -= h * 0.5f;
            BuildRow(panel, r, y, h);
            y -= h * 0.5f + 5f;
        }
        UiKit.Text(panel, "Hint", "Up/Down select    Left/Right change    Enter confirm    Esc back", 24, UiKit.InkSoft, new Vector2(1000, 36), new Vector2(0, -455));
        _canvas.gameObject.SetActive(false);
    }

    void AddHeader(string text, Color c) => _rows.Add(new Row { label = text, header = true, accent = c });

    void AddRow(string label, Func<string> value, Func<float> slider, Action<int> adjust, Action confirm, Kind kind, Color? accent = null) =>
        _rows.Add(new Row { label = label, value = value, slider = slider, adjust = adjust, confirm = confirm, kind = kind, accent = accent ?? UiKit.Gold });

    void BuildRow(RectTransform panel, Row r, float y, float h)
    {
        if (r.header)
        {
            UiKit.Chip(panel, r.label, r.accent, UiKit.Night, new Vector2(-360f, y), 26f);
            return;
        }
        if (r.kind == Kind.Button)
        {
            r.highlight = UiKit.Fill(panel, "Row_" + r.label, new Color(1f, 0.82f, 0.25f, 0f), new Vector2(520f, h + 10f), new Vector2(0f, y));
            UiKit.ButtonBox(r.highlight.transform, r.label.ToUpperInvariant(), r.accent, new Vector2(460f, h), Vector2.zero, 32f);
            return;
        }
        r.highlight = UiKit.Fill(panel, "Row_" + r.label, new Color(1f, 0.82f, 0.25f, 0f), new Vector2(1060, h), new Vector2(0, y));
        var t = r.highlight.transform;
        UiKit.Text(t, "Label", r.label, 32, UiKit.Ink, new Vector2(360, h), new Vector2(-310, 0), TextAlignmentOptions.Left);

        if (r.kind == Kind.Slider)
        {
            var sk = UiKit.Skin;
            var track = UiKit.Sprite_(t, "Track", sk != null ? sk.sliderTrack : null, UiKit.Ink, new Vector2(TrackW, 18f), new Vector2(110f, 0f));
            r.fill = UiKit.Sprite_(track.transform, "Fill", sk != null ? sk.sliderFill : null, r.accent, new Vector2(TrackW - 8f, 10f), Vector2.zero);
            r.fill.rectTransform.pivot = new Vector2(0f, 0.5f);
            r.fill.rectTransform.anchoredPosition = new Vector2(-(TrackW - 8f) * 0.5f, 0f);
            r.handle = UiKit.Sprite_(track.transform, "Handle", sk != null ? sk.sliderHandle : null, Color.white, new Vector2(40f, 44f), Vector2.zero, false).rectTransform;
            r.valueText = UiKit.Text(t, "Value", "", 32, UiKit.Ink, new Vector2(150, h), new Vector2(440, 0), TextAlignmentOptions.Right);
        }
        else if (r.kind == Kind.Input)
        {
            var sk = UiKit.Skin;
            var box = UiKit.Sprite_(t, "Input", sk != null ? sk.input : null, Color.white, new Vector2(TrackW + 110f, 56f), new Vector2(165f, 0f));
            r.valueText = UiKit.Text(box.transform, "Value", "", 30, UiKit.Ink, new Vector2(TrackW + 70f, 56f), Vector2.zero, TextAlignmentOptions.Left);
        }
        else // Toggle
        {
            var sk = UiKit.Skin;
            r.toggle = UiKit.Sprite_(t, "Toggle", sk != null ? sk.toggleTrack : null, UiKit.Success, new Vector2(96f, 52f), new Vector2(440f, 0f));
            r.knob = UiKit.Sprite_(r.toggle.transform, "Knob", sk != null ? sk.toggleKnob : null, Color.white, new Vector2(40f, 40f), Vector2.zero, false).rectTransform;
            r.valueText = UiKit.Text(t, "Value", "", 30, UiKit.InkSoft, new Vector2(140, h), new Vector2(330, 0), TextAlignmentOptions.Right);
        }
    }

    void Refresh()
    {
        for (int i = 0; i < _rows.Count; i++)
        {
            var r = _rows[i];
            if (r.header) continue;
            r.highlight.color = new Color(1f, 0.82f, 0.25f, i == _index ? 0.85f : 0f);
            if (r.valueText != null) r.valueText.text = r.value != null ? r.value() : "";
            if (r.fill != null)
            {
                float f = Mathf.Clamp01(r.slider());
                float fw = TrackW - 8f;
                r.fill.rectTransform.sizeDelta = new Vector2(Mathf.Max(12f, fw * f), 10f);
                if (r.handle != null) r.handle.anchoredPosition = new Vector2(-fw * 0.5f + fw * f, 0f);
            }
            if (r.toggle != null)
            {
                bool on = GameSettings.Fullscreen;
                r.toggle.color = on ? UiKit.Success : UiKit.Track;
                r.knob.anchoredPosition = new Vector2(on ? 22f : -22f, 0f);
            }
        }
    }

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

    void Show(Action onClose)
    {
        _onClose = onClose;
        _openFrame = Time.frameCount;
        _editing = false;
        _canvas.gameObject.SetActive(true);
        _index = FirstSelectable(0, 1);
        Refresh();
        Sfx.Play(SfxId.UiPauseOpen);
    }

    void Close()
    {
        PlayerPrefs.Save();
        _canvas.gameObject.SetActive(false);
        LastCloseFrame = Time.frameCount;
        Sfx.Play(SfxId.UiPauseClose);
        var cb = _onClose;
        _onClose = null;
        cb?.Invoke();
    }

    void ResetAll()
    {
        GameSettings.ResetAll();
        GameSettings.ApplyDisplay();
        Refresh();
    }

    int FirstSelectable(int from, int dir)
    {
        int i = from;
        for (int n = 0; n < _rows.Count; n++)
        {
            i = (i % _rows.Count + _rows.Count) % _rows.Count;
            if (!_rows[i].header) return i;
            i += dir;
        }
        return 0;
    }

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
        if (_canvas == null || !_canvas.gameObject.activeSelf || Time.frameCount == _openFrame) return;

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
            _index = FirstSelectable(_index + v, v);
            Sfx.Play(SfxId.UiMove);
        }
        int h = input.HorizontalStep;
        var row = _rows[_index];
        if (h != 0 && row.adjust != null) { row.adjust(h); Sfx.Play(SfxId.UiMove); }
        if (input.ConfirmPressed && row.confirm != null) { Sfx.Play(SfxId.UiConfirm); row.confirm(); }
        Refresh();
    }
}
