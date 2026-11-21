using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Pilihan tutorial di menu Home: Basic Move (level 1-2) atau Obstacle (level 3-4). Atas/bawah pilih, Confirm mulai, Back tutup.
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
            _inst.Build();
        }
        _inst.Show(onPick);
    }

    Canvas _canvas;
    Image[] _boxes;
    int _sel, _openFrame;
    Action<int> _onPick;

    static readonly string[] Names = { "BASIC MOVE", "OBSTACLE", "BACK" };
    static readonly string[] Descs =
    {
        "Tilt, roll, boost pads, holes and the flag.\nFor levels 1 and 2.",
        "Stoves, oil slicks and glue.\nFor levels 3 and 4.",
        "",
    };

    void Build()
    {
        _canvas = UiKit.NewCanvas("TutorialPickerCanvas", 905, transform);
        var dim = UiKit.Fill(_canvas.transform, "Scrim", new Color(UiKit.Night.r, UiKit.Night.g, UiKit.Night.b, 0.7f), new Vector2(4000, 3000), Vector2.zero, false);
        dim.raycastTarget = true;
        var p = UiKit.Panel(_canvas.transform, "Panel", new Vector2(1100, 780), Vector2.zero, UiKit.Cream);
        UiKit.Text(p, "Title", "TUTORIAL", 90, UiKit.Ink, new Vector2(900, 110), new Vector2(0, 300), TextAlignmentOptions.Center, false, true);

        _boxes = new Image[3];
        float[] ys = { 130f, -70f, -250f };
        for (int i = 0; i < 3; i++)
        {
            bool back = i == 2;
            Vector2 size = back ? new Vector2(420, 90) : new Vector2(900, 160);
            var box = UiKit.Sprite_(p, "Opt" + i, UiKit.Skin != null ? UiKit.Skin.button : null, UiKit.Track, size, new Vector2(0, ys[i]));
            _boxes[i] = box;
            if (back)
                UiKit.Text(box.transform, "L", Names[i], 38, UiKit.Ink, size, new Vector2(0, 5), TextAlignmentOptions.Center, false, true);
            else
            {
                UiKit.Text(box.transform, "L", Names[i], 54, UiKit.Ink, new Vector2(860, 70), new Vector2(0, 38), TextAlignmentOptions.Center, false, true);
                UiKit.Text(box.transform, "D", Descs[i], 28, UiKit.Ink, new Vector2(860, 80), new Vector2(0, -34), TextAlignmentOptions.Center, false);
            }
        }
        _canvas.gameObject.SetActive(false);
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
        Color[] accents = { UiKit.Orange, UiKit.Pink, UiKit.Sky };
        for (int i = 0; i < _boxes.Length; i++) _boxes[i].color = i == _sel ? accents[i] : UiKit.Track;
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
        int v = -input.VerticalStep;
        if (v != 0) { _sel = Mathf.Clamp(_sel + (v > 0 ? 1 : -1), 0, 2); Refresh(); Sfx.Play(SfxId.UiMove); }
        if (input.ConfirmPressed)
        {
            Sfx.Play(SfxId.UiConfirm);
            if (_sel == 2) { Close(); return; }
            var cb = _onPick;
            Close();
            cb?.Invoke(_sel + 1);
        }
    }
}
