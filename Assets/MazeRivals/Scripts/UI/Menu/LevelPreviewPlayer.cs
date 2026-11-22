using UnityEngine;
using UnityEngine.UI;

// Menampilkan preview papan level terpilih di Level Select: memutar rekaman loop (kalau ada), kalau tidak foto statis.
// Muncul dengan fade + zoom halus tiap level berganti. Memakai waktu tanpa skala.
[RequireComponent(typeof(Image))]
public class LevelPreviewPlayer : MonoBehaviour
{
    [SerializeField] Image image;
    [SerializeField] float fadeTime = 0.25f;
    [SerializeField] float zoomFrom = 1.05f;

    Sprite[] _frames;
    float _fps = 12f;
    float _start;
    int _shown = -1;

    void Awake() { if (image == null) image = GetComponent<Image>(); }

    public void Show(LevelData level)
    {
        if (image == null) image = GetComponent<Image>();
        _frames = level != null ? level.previewFrames : null;
        _fps = level != null && level.previewFps > 0f ? level.previewFps : 12f;
        _start = Time.unscaledTime;
        _shown = -1;

        bool hasFrames = _frames != null && _frames.Length > 1;
        Sprite first = hasFrames ? _frames[0] : (level != null ? level.thumbnail : null);
        image.sprite = first;
        image.enabled = first != null;
        enabled = true;
        Apply();
    }

    void Update() => Apply();

    void Apply()
    {
        float t = Time.unscaledTime - _start;

        if (_frames != null && _frames.Length > 1)
        {
            int i = (int)(t * _fps) % _frames.Length;
            if (i != _shown) { _shown = i; image.sprite = _frames[i]; }
        }

        float p = fadeTime > 0f ? Mathf.Clamp01(t / fadeTime) : 1f;
        float e = 1f - (1f - p) * (1f - p);
        var c = image.color; c.a = e; image.color = c;
        transform.localScale = Vector3.one * Mathf.Lerp(zoomFrom, 1f, e);

        // Foto statis tidak perlu Update lagi setelah fade selesai.
        if (p >= 1f && (_frames == null || _frames.Length <= 1)) enabled = false;
    }
}
