using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Popup "How to Play": 3 langkah (Table, Ball, Win). Tampil sekali sebelum match pertama, bisa dilewati,
// dan dibuka lagi dari menu Pause. Konfirmasi/kanan = lanjut, kiri = mundur, Back = lewati.
// Tampilan ada di prefab Resources/UI/HowToPlayOverlay (edit langsung di Unity); skrip ini hanya mengisi teks halaman.
public class HowToPlayOverlay : MonoBehaviour
{
    const string ResourcePath = "UI/HowToPlayOverlay";

    static HowToPlayOverlay _inst;
    public static int LastCloseFrame = -10;
    public static bool IsOpen => _inst != null && _inst.gameObject.activeSelf;

    public static void Open(Action onClose = null)
    {
        if (_inst == null)
        {
            var prefab = Resources.Load<HowToPlayOverlay>(ResourcePath);
            if (prefab == null)
            {
                Debug.LogError("Prefab How to Play tidak ditemukan. Jalankan Tools > Maze Rivals > Buat Prefab Overlay (Settings, How to Play).");
                onClose?.Invoke();
                return;
            }
            _inst = Instantiate(prefab);
            _inst.name = "HowToPlayOverlay";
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

    [SerializeField] Image disc;          // cakram berwarna di belakang ikon
    [SerializeField] Image icon;          // ikon peran (Table, Ball, Flag)
    [SerializeField] TMP_Text title;
    [SerializeField] TMP_Text body;
    [SerializeField] TMP_Text badgeText;
    [SerializeField] Image[] dots;        // isi titik halaman (satu per halaman)
    [SerializeField] TMP_Text nextText;

    int _page, _openFrame;
    Action _onClose;

    void Show(Action onClose)
    {
        _onClose = onClose;
        _openFrame = Time.frameCount;
        _page = 0;
        gameObject.SetActive(true);
        Apply();
        Sfx.Play(SfxId.UiPauseOpen);
    }

    void Apply()
    {
        var pg = Pages[_page];
        var sk = UiKit.Skin;
        Sprite ic = sk == null ? null : _page == 0 ? sk.iconTable : _page == 1 ? sk.iconBall : sk.iconFlag;
        if (icon != null) { icon.sprite = ic; icon.enabled = ic != null; }
        if (disc != null) disc.color = pg.accent;
        if (title != null) title.text = pg.number + ".  " + pg.title;
        if (body != null) body.text = pg.body;
        if (badgeText != null) badgeText.text = pg.badge;
        if (dots != null)
            for (int i = 0; i < dots.Length; i++) if (dots[i] != null) dots[i].color = i == _page ? UiKit.Ink : UiKit.Track;
        if (nextText != null) nextText.text = _page == Pages.Length - 1 ? "START" : "NEXT";
    }

    void Close()
    {
        GameSettings.HowToPlaySeen = true;
        PlayerPrefs.Save();
        LastCloseFrame = Time.frameCount;
        gameObject.SetActive(false);
        var cb = _onClose;
        _onClose = null;
        cb?.Invoke();
    }

    void Update()
    {
        if (Time.frameCount == _openFrame) return;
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
