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

    static Sprite _ring;
    public static Sprite RingSprite
    {
        get
        {
            if (_ring != null) return _ring;
            const int S = 128; const float Rout = 60f, Rin = 48f;
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(S * 0.5f, S * 0.5f));
                    float a = Mathf.Clamp01(Rout - d + 0.5f) * Mathf.Clamp01(d - Rin + 0.5f);
                    px[y * S + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            tex.SetPixels32(px);
            tex.Apply();
            _ring = Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100f);
            return _ring;
        }
    }

    static UiSkin _skin;
    public static UiSkin Skin => _skin != null ? _skin : (_skin = Resources.Load<UiSkin>("UiSkin"));

    public static TMP_FontAsset Font
    {
        get
        {
            if (Skin != null && Skin.bodyFont != null) return Skin.bodyFont;
            if (_font != null) return _font;
            foreach (var t in Object.FindObjectsOfType<TMP_Text>(true))
                if (t != null && t.font != null) { _font = t.font; break; }
            return _font;
        }
    }

    public static TMP_FontAsset DisplayFont => Skin != null && Skin.displayFont != null ? Skin.displayFont : Font;

    // Gambar bersprite (9-slice bila sliced). Kalau sprite kosong, jatuh ke kotak bulat polos.
    public static Image Sprite_(Transform parent, string name, Sprite sprite, Color color, Vector2 size, Vector2 pos, bool sliced = true)
    {
        if (sprite == null) return Fill(parent, name, color, size, pos);
        var rt = Rect(parent, name, size, pos);
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    public static Image KeyCap(Transform parent, string label, Vector2 pos, float size = 26f)
    {
        float w = Mathf.Max(60f, 34f + label.Length * size * 0.62f);
        var img = Skin != null && Skin.keycap != null
            ? Sprite_(parent, "Key_" + label, Skin.keycap, Color.white, new Vector2(w, 58f), pos)
            : Fill(parent, "Key_" + label, Cream, new Vector2(w, 58f), pos);
        Text(img.transform, "L", label, size, Ink, new Vector2(w, 52f), new Vector2(0f, 3f));
        return img;
    }

    public static Image ButtonBox(Transform parent, string label, Color color, Vector2 size, Vector2 pos, float fontSize = 34f)
    {
        var img = Sprite_(parent, "Btn_" + label, Skin != null ? Skin.button : null, color, size, pos);
        Text(img.transform, "L", label, fontSize, Ink, size, new Vector2(0f, 5f), TextAlignmentOptions.Center, false, true);
        return img;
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
        s.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;   // 1920x1080 selalu muat penuh (16:10, 21:9, dll tidak terpotong)
        go.AddComponent<GraphicRaycaster>();
        return c;
    }

    // Memindahkan anchor elemen ke sisi/pojok layar tanpa menggeser posisinya di rasio 16:9 (1920x1080).
    // anchor: (0,0) kiri-bawah, (1,1) kanan-atas, (0.5,0) tengah-bawah, dst. Di rasio lain elemen tetap menempel ke sisi itu.
    public static void Pin(RectTransform rt, Vector2 anchor)
    {
        Vector2 shift = new Vector2((anchor.x - 0.5f) * 1920f, (anchor.y - 0.5f) * 1080f);
        rt.anchorMin = rt.anchorMax = anchor;
        rt.anchoredPosition -= shift;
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
        if (Skin != null && Skin.panelModal != null)
            return (RectTransform)Sprite_(parent, name, Skin.panelModal, Color.white, size, pos).transform;
        var outer = Fill(parent, name, Ink, size, pos);
        var inner = Fill(outer.transform, "Fill", fill, size - Vector2.one * border * 2f, Vector2.zero);
        return (RectTransform)inner.transform;
    }

    public static TMP_Text Text(Transform parent, string name, string text, float size, Color color, Vector2 box, Vector2 pos,
                                TextAlignmentOptions align = TextAlignmentOptions.Center, bool bold = true, bool display = false)
    {
        var rt = Rect(parent, name, box, pos);
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        var f = display ? DisplayFont : Font;
        if (f != null) t.font = f;
        t.text = text;
        t.fontSize = size;
        t.color = color;
        t.alignment = align;
        t.enableWordWrapping = true;
        t.overflowMode = TextOverflowModes.Overflow;
        t.raycastTarget = false;
        if (bold && !display) t.fontStyle = FontStyles.Bold;
        return t;
    }

    // Pil kecil berwarna dengan teks, ukuran mengikuti panjang teks.
    public static void Chip(Transform parent, string label, Color fill, Color textColor, Vector2 pos, float size = 24f)
    {
        float w = 44f + label.Length * size * 0.6f;
        if (Skin != null && Skin.badge != null)
        {
            var b = Sprite_(parent, "Chip_" + label, Skin.badge, fill, new Vector2(w, size + 26f), pos);
            Text(b.transform, "Label", label, size, textColor, new Vector2(w, size + 20f), new Vector2(0f, 3f), TextAlignmentOptions.Center, false, true);
            return;
        }
        var outer = Fill(parent, "Chip_" + label, Ink, new Vector2(w, size + 20f), pos);
        Fill(outer.transform, "Fill", fill, new Vector2(w - 6f, size + 14f), Vector2.zero);
        Text(outer.transform, "Label", label, size, textColor, new Vector2(w, size + 20f), Vector2.zero, TextAlignmentOptions.Center, false, true);
    }
}
