using System.Collections;
using UnityEngine;

/// <summary>
/// Penanda peran di bawah dan di atas kucing: lingkaran berwarna di lantai konter (selalu tampil) dan
/// ikon peran melayang di atas kepala (muncul sebentar tiap ronde mulai). Kucing BOLA memakai warna bola
/// dan ikon bola; kucing MEJA memakai warna kayu netral dan ikon papan.
/// Semua gambar dibuat lewat kode, tidak butuh aset.
/// </summary>
public class RoleMarker : MonoBehaviour
{
    public bool isBall;
    public Color color = new Color(0.97f, 0.59f, 0.24f);
    public float discSize = 6.2f;
    public float iconSize = 2.2f;
    public Vector3 iconOffset = new Vector3(0f, 6.6f, 0f);
    public float showSeconds = 2.6f;

    static readonly Color TableColor = new Color(0.4f, 0.48f, 0.68f);

    Transform _disc, _icon, _iconTint;
    SpriteRenderer _discSr, _tintSr;
    float _groundY;
    Camera _cam;
    Coroutine _showing;

    static Sprite _ringSprite, _badgeSprite, _ballSprite, _boardSprite;

    bool _hasPlayerColor;

    Color Tint => isBall ? color : TableColor;
    // Lingkaran lantai = identitas pemain: selalu warna aksen kucingnya (ikon peran tetap dibedakan bola/meja).
    Color DiscTint => _hasPlayerColor ? color : Tint;

    void Start()
    {
        _groundY = transform.position.y - 0.06f;
        Build();
        Refresh();
        ShowRole();
    }

    public void SetColor(Color c)
    {
        color = c;
        _hasPlayerColor = true;
        Refresh();
    }

    public void ShowRole()
    {
        if (_icon == null) return;
        if (_showing != null) StopCoroutine(_showing);
        _showing = StartCoroutine(ShowRoutine());
    }

    void Build()
    {
        var d = new GameObject("PenandaLantai_" + (isBall ? "Bola" : "Meja"));
        _disc = d.transform;
        _disc.rotation = Quaternion.Euler(90f, 0f, 0f);
        _discSr = d.AddComponent<SpriteRenderer>();
        _discSr.sprite = RingSprite();
        _discSr.sortingOrder = 5;
        float s = discSize / (_discSr.sprite.rect.width / _discSr.sprite.pixelsPerUnit);
        _disc.localScale = Vector3.one * s;

        var i = new GameObject("IkonPeran_" + (isBall ? "Bola" : "Meja"));
        _icon = i.transform;
        var badge = new GameObject("Latar");
        badge.transform.SetParent(_icon, false);
        var bsr = badge.AddComponent<SpriteRenderer>();
        bsr.sprite = BadgeSprite();
        bsr.sortingOrder = 110;
        float bs = iconSize / (bsr.sprite.rect.width / bsr.sprite.pixelsPerUnit);
        badge.transform.localScale = Vector3.one * bs;

        var t = new GameObject("Isi");
        t.transform.SetParent(_icon, false);
        _iconTint = t.transform;
        _tintSr = t.AddComponent<SpriteRenderer>();
        _tintSr.sprite = isBall ? BallSprite() : BoardSprite();
        _tintSr.sortingOrder = 111;
        t.transform.localScale = Vector3.one * (bs * 0.8f);
        t.transform.localPosition = new Vector3(0f, 0f, -0.01f);
        if (!isBall) t.transform.localRotation = Quaternion.Euler(0f, 0f, -14f);
        _icon.localScale = Vector3.zero;
    }

    void Refresh()
    {
        if (_discSr != null)
        {
            Color c = DiscTint; c.a = (isBall || _hasPlayerColor) ? 0.95f : 0.8f;
            _discSr.color = c;
        }
        if (_tintSr != null) _tintSr.color = Tint;
    }

    void LateUpdate()
    {
        if (_disc != null) _disc.position = new Vector3(transform.position.x, _groundY, transform.position.z);
        if (_icon != null)
        {
            if (_cam == null) _cam = Camera.main;
            _icon.position = transform.position + iconOffset;
            if (_cam != null) _icon.rotation = _cam.transform.rotation;
        }
    }

    void OnDestroy()
    {
        if (_disc != null) Destroy(_disc.gameObject);
        if (_icon != null) Destroy(_icon.gameObject);
    }

    IEnumerator ShowRoutine()
    {
        float t = 0f, popTime = 0.35f;
        while (t < popTime)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / popTime);
            // pop dengan sedikit melambung
            float s = k < 0.7f ? Mathf.Lerp(0f, 1.25f, k / 0.7f) : Mathf.Lerp(1.25f, 1f, (k - 0.7f) / 0.3f);
            _icon.localScale = Vector3.one * s;
            yield return null;
        }
        _icon.localScale = Vector3.one;
        yield return new WaitForSeconds(showSeconds);
        t = 0f;
        while (t < 0.3f)
        {
            t += Time.deltaTime;
            _icon.localScale = Vector3.one * (1f - Mathf.Clamp01(t / 0.3f));
            yield return null;
        }
        _icon.localScale = Vector3.zero;
        _showing = null;
    }

    // ---------------- sprite buatan kode ----------------

    static Sprite Make(int n, System.Func<float, float, Color32> f)
    {
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
        var px = new Color32[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
                px[y * n + x] = f((x + 0.5f) / n * 2f - 1f, (y + 0.5f) / n * 2f - 1f);
        tex.SetPixels32(px);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n / 2f);
    }

    static float Soft(float d, float edge, float w) => Mathf.Clamp01((edge - d) / w + 0.5f);

    static Sprite RingSprite()
    {
        if (_ringSprite != null) return _ringSprite;
        _ringSprite = Make(128, (x, y) =>
        {
            float d = Mathf.Sqrt(x * x + y * y);
            float outer = Soft(d, 0.97f, 0.05f);
            float inner = Soft(d, 0.76f, 0.05f);
            float ring = outer * (1f - inner);
            float fill = 0.22f * inner;
            float a = Mathf.Clamp01(ring + fill);
            return new Color32(255, 255, 255, (byte)(a * 255f));
        });
        return _ringSprite;
    }

    static Sprite BadgeSprite()
    {
        if (_badgeSprite != null) return _badgeSprite;
        _badgeSprite = Make(96, (x, y) =>
        {
            float d = Mathf.Sqrt(x * x + y * y);
            float a = Soft(d, 0.98f, 0.04f);
            bool edge = d > 0.86f;
            return edge ? new Color32(60, 40, 90, (byte)(a * 255f)) : new Color32(255, 255, 255, (byte)(a * 255f));
        });
        return _badgeSprite;
    }

    static Sprite BallSprite()
    {
        if (_ballSprite != null) return _ballSprite;
        _ballSprite = Make(96, (x, y) =>
        {
            float d = Mathf.Sqrt(x * x + y * y);
            float a = Soft(d, 0.9f, 0.05f);
            // kilau di kiri atas dibuat lebih terang, tepi bawah sedikit gelap (tetap putih-abu supaya bisa diwarnai)
            float shade = 1f - 0.22f * Mathf.Clamp01((y * -0.6f + x * 0.4f) + 0.2f);
            float hl = Mathf.Clamp01(1f - Mathf.Sqrt((x + 0.35f) * (x + 0.35f) + (y - 0.35f) * (y - 0.35f)) / 0.3f);
            float v = Mathf.Clamp01(shade + hl * 0.35f);
            byte b = (byte)(v * 255f);
            return new Color32(b, b, b, (byte)(a * 255f));
        });
        return _ballSprite;
    }

    static Sprite BoardSprite()
    {
        if (_boardSprite != null) return _boardSprite;
        _boardSprite = Make(96, (x, y) =>
        {
            // papan: persegi panjang membulat, dengan garis tengah gelap (tumpuan)
            float dx = Mathf.Abs(x) - 0.78f, dy = Mathf.Abs(y) - 0.5f;
            float d = Mathf.Sqrt(Mathf.Max(dx, 0f) * Mathf.Max(dx, 0f) + Mathf.Max(dy, 0f) * Mathf.Max(dy, 0f)) + Mathf.Min(Mathf.Max(dx, dy), 0f);
            float a = Soft(d, 0.12f, 0.05f);
            float v = Mathf.Abs(x) < 0.07f ? 0.6f : 1f;
            byte b = (byte)(v * 255f);
            return new Color32(b, b, b, (byte)(a * 255f));
        });
        return _boardSprite;
    }
}
