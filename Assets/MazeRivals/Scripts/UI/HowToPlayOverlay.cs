using System;
using TMPro;
using UnityEngine;

// Popup "How to Play": 3 langkah (Table, Ball, Win). Tampil sekali sebelum match pertama, bisa dilewati,
// dan dibuka lagi dari menu Pause. Konfirmasi/kanan = lanjut, kiri = mundur, Back = lewati.
public class HowToPlayOverlay : MonoBehaviour
{
    static HowToPlayOverlay _inst;
    public static int LastCloseFrame = -10;
    public static bool IsOpen => _inst != null && _inst._canvas != null && _inst._canvas.gameObject.activeSelf;

    public static void Open(Action onClose = null)
    {
        if (_inst == null)
        {
            var go = new GameObject("HowToPlayOverlay");
            _inst = go.AddComponent<HowToPlayOverlay>();
            _inst.Build();
        }
        _inst.Show(onClose);
    }

    struct Page { public string number, title, body, badge; public Color accent; }

    static readonly Page[] Pages =
    {
        new Page { number = "1", title = "TABLE", body = "Tilt the table to steer the ball away from the holes.\nOn skill levels, trigger the stove TRAP to burn the ball!", badge = "Q = TRAP", accent = UiKit.Pink },
        new Page { number = "2", title = "BALL", body = "Roll to the flag before the timer runs out.\nDon't fall into a hole or touch a hot stove!", badge = "R Shift = BOOST", accent = UiKit.Orange },
        new Page { number = "3", title = "WIN", body = "The fastest ball to the flag wins the round.\nRoles swap every round. Best of 4!", badge = "ROUND 1-4", accent = UiKit.Green },
    };

    Canvas _canvas;
    TMP_Text _num, _title, _body, _next;
    UnityEngine.UI.Image _numBg;
    RectTransform _badgeHolder;
    UnityEngine.UI.Image[] _dots;
    int _page, _openFrame;
    Action _onClose;

    void Build()
    {
        _canvas = UiKit.NewCanvas("HowToPlayCanvas", 910, transform);
        var dim = UiKit.Fill(_canvas.transform, "Scrim", new Color(UiKit.Night.r, UiKit.Night.g, UiKit.Night.b, 0.7f), new Vector2(4000, 3000), Vector2.zero, false);
        dim.raycastTarget = true;
        var p = UiKit.Panel(_canvas.transform, "Panel", new Vector2(1100, 800), Vector2.zero, UiKit.Cream);
        UiKit.Text(p, "Title", "HOW TO PLAY", 76, UiKit.Ink, new Vector2(900, 100), new Vector2(0, 320));

        _numBg = UiKit.Fill(p, "NumBg", UiKit.Ink, new Vector2(100, 100), new Vector2(0, 200));
        var inner = UiKit.Fill(_numBg.transform, "Fill", UiKit.Pink, new Vector2(88, 88), Vector2.zero);
        _numBg = inner;
        _num = UiKit.Text(inner.transform, "Num", "1", 56, UiKit.Night, new Vector2(88, 88), Vector2.zero);
        _title = UiKit.Text(p, "Step", "", 80, UiKit.Ink, new Vector2(900, 110), new Vector2(0, 90));
        _body = UiKit.Text(p, "Body", "", 36, UiKit.InkSoft, new Vector2(900, 200), new Vector2(0, -50), TextAlignmentOptions.Center, false);
        _badgeHolder = UiKit.Rect(p, "Badge", new Vector2(600, 60), new Vector2(0, -190));

        _dots = new UnityEngine.UI.Image[Pages.Length];
        for (int i = 0; i < Pages.Length; i++)
        {
            var d = UiKit.Fill(p, "Dot" + i, UiKit.Ink, new Vector2(26, 26), new Vector2((i - 1) * 44f, -270));
            _dots[i] = UiKit.Fill(d.transform, "Fill", UiKit.Track, new Vector2(18, 18), Vector2.zero);
        }
        var skip = UiKit.Fill(p, "Skip", UiKit.Ink, new Vector2(300, 80), new Vector2(-190, -340));
        UiKit.Fill(skip.transform, "Fill", UiKit.Track, new Vector2(288, 68), Vector2.zero);
        UiKit.Text(skip.transform, "L", "SKIP (Esc)", 32, UiKit.InkSoft, new Vector2(300, 80), Vector2.zero);
        var nx = UiKit.Fill(p, "Next", UiKit.Ink, new Vector2(300, 80), new Vector2(190, -340));
        UiKit.Fill(nx.transform, "Fill", UiKit.Success, new Vector2(288, 68), Vector2.zero);
        _next = UiKit.Text(nx.transform, "L", "NEXT", 34, Color.white, new Vector2(300, 80), Vector2.zero);
        _canvas.gameObject.SetActive(false);
    }

    void Show(Action onClose)
    {
        _onClose = onClose;
        _openFrame = Time.frameCount;
        _page = 0;
        _canvas.gameObject.SetActive(true);
        Apply();
        Sfx.Play(SfxId.UiPauseOpen);
    }

    void Apply()
    {
        var pg = Pages[_page];
        _num.text = pg.number;
        _numBg.color = pg.accent;
        _title.text = pg.title;
        _body.text = pg.body;
        for (int i = _badgeHolder.childCount - 1; i >= 0; i--) Destroy(_badgeHolder.GetChild(i).gameObject);
        UiKit.Chip(_badgeHolder, pg.badge, UiKit.Gold, UiKit.Ink, Vector2.zero, 30f);
        for (int i = 0; i < _dots.Length; i++) _dots[i].color = i == _page ? UiKit.Ink : UiKit.Track;
        _next.text = _page == Pages.Length - 1 ? "START" : "NEXT";
    }

    void Close()
    {
        GameSettings.HowToPlaySeen = true;
        PlayerPrefs.Save();
        LastCloseFrame = Time.frameCount;
        _canvas.gameObject.SetActive(false);
        var cb = _onClose;
        _onClose = null;
        cb?.Invoke();
    }

    void Update()
    {
        if (_canvas == null || !_canvas.gameObject.activeSelf || Time.frameCount == _openFrame) return;
        var provider = InputProvider.Instance;
        IMenuInput input = provider != null ? provider.MenuAny : null;
        if (input == null) return;

        if (input.BackPressed) { Close(); return; }
        int h = input.HorizontalStep;
        if (h > 0 || input.ConfirmPressed)
        {
            if (_page >= Pages.Length - 1) { Sfx.Play(SfxId.UiConfirm); Close(); return; }
            _page++; Apply(); Sfx.Play(SfxId.UiMove);
        }
        else if (h < 0 && _page > 0) { _page--; Apply(); Sfx.Play(SfxId.UiMove); }
    }
}
