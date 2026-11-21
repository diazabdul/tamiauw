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
        public Image fill;
    }

    Canvas _canvas;
    readonly List<Row> _rows = new List<Row>();
    int _index;
    int _openFrame;
    Action _onClose;
    bool _editing;
    bool _editA;
    string _buffer = "";

    void Build()
    {
        _canvas = UiKit.NewCanvas("SettingsCanvas", 900, transform);
        var dim = UiKit.Fill(_canvas.transform, "Scrim", new Color(UiKit.Night.r, UiKit.Night.g, UiKit.Night.b, 0.7f), new Vector2(4000, 3000), Vector2.zero, false);
        dim.raycastTarget = true;

        var panel = UiKit.Panel(_canvas.transform, "Panel", new Vector2(1060, 940), Vector2.zero, UiKit.Cream);
        UiKit.Text(panel, "Title", "SETTINGS", 80, UiKit.Ink, new Vector2(900, 100), new Vector2(0, 390));

        AddHeader("PLAYER A", UiKit.Orange);
        AddRow("Nickname", () => _editing && _editA ? _buffer + "_" : GameSettings.GetName(true), null, null, () => BeginEdit(true));
        AddRow("Sensitivity", () => GameSettings.GetSensitivity(true).ToString("0.0") + "x",
               () => Mathf.InverseLerp(GameSettings.MinSensitivity, GameSettings.MaxSensitivity, GameSettings.GetSensitivity(true)),
               d => GameSettings.SetSensitivity(true, GameSettings.GetSensitivity(true) + d * 0.1f), null);
        AddHeader("PLAYER B", UiKit.Pink);
        AddRow("Nickname", () => _editing && !_editA ? _buffer + "_" : GameSettings.GetName(false), null, null, () => BeginEdit(false));
        AddRow("Sensitivity", () => GameSettings.GetSensitivity(false).ToString("0.0") + "x",
               () => Mathf.InverseLerp(GameSettings.MinSensitivity, GameSettings.MaxSensitivity, GameSettings.GetSensitivity(false)),
               d => GameSettings.SetSensitivity(false, GameSettings.GetSensitivity(false) + d * 0.1f), null);
        AddHeader("AUDIO & DISPLAY", UiKit.Sky);
        AddRow("Music", () => Pct(Bus(SoundBus.Music)), () => Bus(SoundBus.Music), d => SetBus(d, SoundBus.Music), null);
        AddRow("Sound FX", () => Pct(Bus(SoundBus.Sfx)), () => Bus(SoundBus.Sfx), d => { SetBus(d, SoundBus.Sfx, SoundBus.Ui, SoundBus.Loop); Sfx.Play(SfxId.UiMove); }, null);
        AddRow("Master", () => Pct(Master()), Master, d => { var a = AudioManager.Instance; if (a != null) a.MasterVolume = Mathf.Clamp01(a.MasterVolume + d * 0.1f); }, null);
        AddRow("Fullscreen", () => GameSettings.Fullscreen ? "ON" : "OFF", null, d => GameSettings.Fullscreen = !GameSettings.Fullscreen, () => GameSettings.Fullscreen = !GameSettings.Fullscreen);
        AddRow("Reset to default", () => "", null, null, ResetAll);
        AddRow("Back", () => "", null, null, Close);

        float y = 310f;
        foreach (var r in _rows)
        {
            float h = r.header ? 56f : 58f;
            y -= h * 0.5f;
            BuildRow(panel, r, y, h);
            y -= h * 0.5f + 4f;
        }
        UiKit.Text(panel, "Hint", "Up/Down select   Left/Right change   Enter confirm   Esc back", 26, UiKit.InkSoft, new Vector2(980, 40), new Vector2(0, -415));
        _canvas.gameObject.SetActive(false);
    }

    void AddHeader(string text, Color c) => _rows.Add(new Row { label = text, header = true, accent = c });

    void AddRow(string label, Func<string> value, Func<float> slider, Action<int> adjust, Action confirm) =>
        _rows.Add(new Row { label = label, value = value, slider = slider, adjust = adjust, confirm = confirm, accent = UiKit.Gold });

    void BuildRow(RectTransform panel, Row r, float y, float h)
    {
        if (r.header)
        {
            UiKit.Chip(panel, r.label, r.accent, UiKit.Night, new Vector2(-330f, y), 26f);
            return;
        }
        r.highlight = UiKit.Fill(panel, "Row_" + r.label, new Color(1f, 0.82f, 0.25f, 0f), new Vector2(940, h), new Vector2(0, y));
        UiKit.Text(r.highlight.transform, "Label", r.label, 30, UiKit.Ink, new Vector2(380, h), new Vector2(-250, 0), TextAlignmentOptions.Left);
        if (r.slider != null)
        {
            var track = UiKit.Fill(r.highlight.transform, "Track", UiKit.Ink, new Vector2(300, 22), new Vector2(60, 0));
            UiKit.Fill(track.transform, "Back", UiKit.Track, new Vector2(294, 16), Vector2.zero);
            r.fill = UiKit.Fill(track.transform, "Fill", UiKit.Sky, new Vector2(294, 16), Vector2.zero);
            r.fill.rectTransform.pivot = new Vector2(0f, 0.5f);
            r.fill.rectTransform.anchoredPosition = new Vector2(-147f, 0f);
        }
        r.valueText = UiKit.Text(r.highlight.transform, "Value", "", 32, UiKit.Ink, new Vector2(230, h), new Vector2(340, 0), TextAlignmentOptions.Right);
    }

    void Refresh()
    {
        for (int i = 0; i < _rows.Count; i++)
        {
            var r = _rows[i];
            if (r.header) continue;
            r.highlight.color = new Color(1f, 0.82f, 0.25f, i == _index ? 0.85f : 0f);
            r.valueText.text = r.value != null ? r.value() : "";
            if (r.fill != null)
                r.fill.rectTransform.sizeDelta = new Vector2(Mathf.Max(6f, 294f * Mathf.Clamp01(r.slider())), 16f);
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
