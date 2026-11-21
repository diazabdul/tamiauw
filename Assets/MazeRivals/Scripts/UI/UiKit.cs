using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Pembantu kecil untuk UI "Mint & Krem" yang dibuat lewat kode (overlay Settings, How to Play).
public static class UiKit
{
    public static readonly Color Cream = new Color32(255, 246, 229, 255);
    public static readonly Color Sand = new Color32(255, 230, 194, 255);
    public static readonly Color Ink = new Color32(43, 30, 63, 255);
    public static readonly Color InkSoft = new Color32(111, 95, 134, 255);
    public static readonly Color Gold = new Color32(255, 210, 63, 255);
    public static readonly Color Orange = new Color32(255, 138, 31, 255);
    public static readonly Color Pink = new Color32(255, 90, 138, 255);
    public static readonly Color Sky = new Color32(46, 197, 232, 255);
    public static readonly Color Green = new Color32(139, 203, 58, 255);
    public static readonly Color Success = new Color32(46, 211, 166, 255);
    public static readonly Color Track = new Color32(244, 240, 250, 255);
    public static readonly Color Night = new Color32(30, 22, 51, 255);

    static Sprite _round;
    static TMP_FontAsset _font;

    public static Sprite Round
    {
        get
        {
            if (_round != null) return _round;
            const int S = 64; const float R = 22f;
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float cx = Mathf.Clamp(x + 0.5f, R, S - R), cy = Mathf.Clamp(y + 0.5f, R, S - R);
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                    float a = Mathf.Clamp01(R - d + 0.5f);
                    px[y * S + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            tex.SetPixels32(px);
            tex.Apply();
            _round = Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(24, 24, 24, 24));
            return _round;
        }
    }

    public static TMP_FontAsset Font
    {
        get
        {
            if (_font != null) return _font;
            foreach (var t in Object.FindObjectsOfType<TMP_Text>(true))
                if (t != null && t.font != null) { _font = t.font; break; }
            return _font;
        }
    }

    public static Canvas NewCanvas(string name, int order, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var c = go.AddComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = order;
        var s = go.AddComponent<CanvasScaler>();
        s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        s.referenceResolution = new Vector2(1920f, 1080f);
        s.matchWidthOrHeight = 0.5f;
        go.AddComponent<GraphicRaycaster>();
        return c;
    }

    public static RectTransform Rect(Transform parent, string name, Vector2 size, Vector2 pos)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = size;
        rt.anchoredPosition = pos;
        return rt;
    }

    public static Image Fill(Transform parent, string name, Color color, Vector2 size, Vector2 pos, bool rounded = true)
    {
        var rt = Rect(parent, name, size, pos);
        var img = rt.gameObject.AddComponent<Image>();
        if (rounded) { img.sprite = Round; img.type = Image.Type.Sliced; }
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    // Panel krem dengan garis tepi ink; mengembalikan RectTransform isi.
    public static RectTransform Panel(Transform parent, string name, Vector2 size, Vector2 pos, Color fill, float border = 5f)
    {
        var outer = Fill(parent, name, Ink, size, pos);
        var inner = Fill(outer.transform, "Fill", fill, size - Vector2.one * border * 2f, Vector2.zero);
        return (RectTransform)inner.transform;
    }

    public static TMP_Text Text(Transform parent, string name, string text, float size, Color color, Vector2 box, Vector2 pos,
                                TextAlignmentOptions align = TextAlignmentOptions.Center, bool bold = true)
    {
        var rt = Rect(parent, name, box, pos);
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        if (Font != null) t.font = Font;
        t.text = text;
        t.fontSize = size;
        t.color = color;
        t.alignment = align;
        t.enableWordWrapping = true;
        t.overflowMode = TextOverflowModes.Overflow;
        t.raycastTarget = false;
        if (bold) t.fontStyle = FontStyles.Bold;
        return t;
    }

    // Pil kecil berwarna dengan teks, ukuran mengikuti panjang teks.
    public static void Chip(Transform parent, string label, Color fill, Color textColor, Vector2 pos, float size = 24f)
    {
        float w = 30f + label.Length * size * 0.58f;
        var outer = Fill(parent, "Chip_" + label, Ink, new Vector2(w, size + 20f), pos);
        Fill(outer.transform, "Fill", fill, new Vector2(w - 6f, size + 14f), Vector2.zero);
        Text(outer.transform, "Label", label, size, textColor, new Vector2(w, size + 20f), Vector2.zero);
    }
}
