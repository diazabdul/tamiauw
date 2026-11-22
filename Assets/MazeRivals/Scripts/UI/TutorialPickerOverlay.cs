using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Pilihan tutorial di menu Home: dua kartu horizontal dengan thumbnail (Basic Move untuk level 1-2, Obstacle untuk level 3-4).
// Kiri/kanan pilih, Confirm mulai, Back tutup. Kartu terpilih membesar dan diberi glow warna aksen.
public class TutorialPickerOverlay : MonoBehaviour
{
    static TutorialPickerOverlay _inst;
    public static int LastCloseFrame = -10;
    public static bool IsOpen => _inst != null && _inst._canvas != null && _inst._canvas.gameObject.activeSelf;

    public static void Open(Action<int> onPick)
    {
        if (_inst == null)
        {
            var go = new GameObject("TutorialPickerOverlay");
            _inst = go.AddComponent<TutorialPickerOverlay>();
        }
        _inst.Build();      // dibangun ulang tiap dibuka supaya label "WATCHED/NEW" selalu terbaru
        _inst.Show(onPick);
    }

    class Card
    {
        public RectTransform root;
        public Image glow, body;
        public Color accent;
    }

    Canvas _canvas;
    Card[] _cards;
    int _sel, _openFrame;
    Action<int> _onPick;

    void Build()
    {
        if (_canvas != null) Destroy(_canvas.gameObject);
        _canvas = UiKit.NewCanvas("TutorialPickerCanvas", 905, transform);
        var dim = UiKit.Fill(_canvas.transform, "Scrim", new Color(UiKit.Night.r, UiKit.Night.g, UiKit.Night.b, 0.72f), new Vector2(4000, 3000), Vector2.zero, false);
        dim.raycastTarget = true;
        var p = UiKit.Panel(_canvas.transform, "Panel", new Vector2(1560, 860), Vector2.zero, UiKit.Cream);
        UiKit.Text(p, "Title", "TUTORIAL", 92, UiKit.Ink, new Vector2(900, 110), new Vector2(0, 345), TextAlignmentOptions.Center, false, true);
        UiKit.Text(p, "Sub", "Pick one to watch. It also plays once before the matching levels.", 30, UiKit.InkSoft, new Vector2(1300, 50), new Vector2(0, 268), TextAlignmentOptions.Center, false);

        _cards = new Card[2];
        _cards[0] = BuildCard(p, new Vector2(-365f, -20f), 1, "BASIC MOVE", "Tilt the table, roll the ball, use boost pads and avoid holes.", "LEVELS 1-2", UiKit.Orange, new Color32(196, 240, 222, 255));
        _cards[1] = BuildCard(p, new Vector2(365f, -20f), 2, "OBSTACLE", "Stoves, slippery oil and sticky glue change how the ball moves.", "LEVELS 3-4", UiKit.Pink, new Color32(255, 222, 196, 255));

        UiKit.Text(p, "Hint", "<  >  choose        Enter  watch        Esc  back", 30, UiKit.InkSoft, new Vector2(1100, 50), new Vector2(0, -385), TextAlignmentOptions.Center, false);
        _canvas.gameObject.SetActive(false);
    }

    Card BuildCard(Transform parent, Vector2 pos, int part, string title, string desc, string levels, Color accent, Color thumbBg)
    {
        var c = new Card { accent = accent };
        var holder = UiKit.Rect(parent, "Card" + part, new Vector2(680, 600), pos);
        c.root = holder;
        c.glow = UiKit.Fill(holder, "Glow", accent, new Vector2(716, 636), Vector2.zero);
        var sk = UiKit.Skin;
        c.body = UiKit.Sprite_(holder, "Body", sk != null ? sk.panelModal : null, Color.white, new Vector2(680, 600), Vector2.zero);

        // Thumbnail
        var frame = UiKit.Fill(c.body.transform, "ThumbFrame", UiKit.Ink, new Vector2(616, 270), new Vector2(0, 145));
        var thumb = UiKit.Fill(frame.transform, "Thumb", thumbBg, new Vector2(604, 258), Vector2.zero);
        BuildThumb(thumb.transform, part);

        // Teks
        UiKit.Text(c.body.transform, "Name", title, 58, UiKit.Ink, new Vector2(620, 70), new Vector2(0, -35), TextAlignmentOptions.Center, false, true);
        UiKit.Text(c.body.transform, "Desc", desc, 28, UiKit.InkSoft, new Vector2(560, 90), new Vector2(0, -115), TextAlignmentOptions.Center, false);
        UiKit.Chip(c.body.transform, levels, UiKit.Gold, UiKit.Ink, new Vector2(-120, -215), 26f);
        bool seen = GameSettings.TutorialSeen(part);
        UiKit.Chip(c.body.transform, seen ? "WATCHED" : "NEW", seen ? UiKit.Success : UiKit.Pink, seen ? UiKit.Ink : Color.white, new Vector2(135, -215), 26f);
        return c;
    }

    // Ilustrasi sederhana dari ikon skin dan blob warna (bisa diganti screenshot nanti).
    void BuildThumb(Transform t, int part)
    {
        var sk = UiKit.Skin;
        if (part == 1)
        {
            Icon(t, sk != null ? sk.iconTable : null, new Vector2(-190, 10), 120f);
            Icon(t, sk != null ? sk.iconBall : null, new Vector2(0, 10), 120f);
            Icon(t, sk != null ? sk.iconFlag : null, new Vector2(190, 10), 120f);
            Arrow(t, new Vector2(-95, 10));
            Arrow(t, new Vector2(95, 10));
            UiKit.Text(t, "Cap", "TILT  >  ROLL  >  FLAG", 26, UiKit.Ink, new Vector2(560, 40), new Vector2(0, -92), TextAlignmentOptions.Center, false, true);
        }
        else
        {
            Icon(t, sk != null ? sk.iconTrap : null, new Vector2(-190, 10), 120f);
            Blob(t, new Vector2(0, 10), new Color32(255, 176, 41, 255));
            Blob(t, new Vector2(190, 10), Color.white);
            UiKit.Text(t, "Cap", "STOVE      OIL      GLUE", 26, UiKit.Ink, new Vector2(560, 40), new Vector2(0, -92), TextAlignmentOptions.Center, false, true);
        }
    }

    static void Icon(Transform t, Sprite s, Vector2 pos, float size)
    {
        if (s == null) { UiKit.Fill(t, "IconFallback", UiKit.Ink, new Vector2(size * 0.7f, size * 0.7f), pos); return; }
        UiKit.Sprite_(t, "Icon", s, UiKit.Ink, new Vector2(size, size), pos, false);
    }

    static void Blob(Transform t, Vector2 pos, Color color)
    {
        var o = UiKit.Fill(t, "BlobOutline", UiKit.Ink, new Vector2(134, 104), pos);
        UiKit.Fill(o.transform, "Blob", color, new Vector2(122, 92), Vector2.zero);
    }

    static void Arrow(Transform t, Vector2 pos)
    {
        UiKit.Text(t, "Arrow", ">", 54, UiKit.Ink, new Vector2(60, 70), pos, TextAlignmentOptions.Center, false, true);
    }

    void Show(Action<int> onPick)
    {
        _onPick = onPick;
        _sel = 0;
        _openFrame = Time.frameCount;
        _canvas.gameObject.SetActive(true);
        Refresh();
        Sfx.Play(SfxId.UiPauseOpen);
    }

    void Refresh()
    {
        for (int i = 0; i < _cards.Length; i++)
        {
            bool on = i == _sel;
            _cards[i].glow.gameObject.SetActive(on);
            _cards[i].root.localScale = Vector3.one * (on ? 1.04f : 0.95f);
            _cards[i].body.color = on ? Color.white : new Color(0.86f, 0.84f, 0.9f, 1f);
        }
    }

    void Close()
    {
        LastCloseFrame = Time.frameCount;
        _canvas.gameObject.SetActive(false);
    }

    void Update()
    {
        if (!IsOpen || Time.frameCount == _openFrame) return;
        var provider = InputProvider.Instance;
        IMenuInput input = provider != null ? provider.MenuAny : null;
        if (input == null) return;

        if (input.BackPressed) { Close(); return; }
        int h = input.HorizontalStep;
        if (h != 0)
        {
            int next = Mathf.Clamp(_sel + (h > 0 ? 1 : -1), 0, _cards.Length - 1);
            if (next != _sel) { _sel = next; Refresh(); Sfx.Play(SfxId.UiMove); }
        }
        if (input.ConfirmPressed)
        {
            Sfx.Play(SfxId.UiConfirm);
            var cb = _onPick;
            Close();
            cb?.Invoke(_sel + 1);
        }
    }
}
