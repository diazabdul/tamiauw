using UnityEngine;
using UnityEngine.UI;

// Satu kaki kucing yang melayang naik dari bawah ke atas layar, sambil bergoyang dan berputar pelan,
// lalu muncul lagi dari bawah dengan ukuran dan kecepatan acak. Letakkan beberapa di layer "Paws".
public class FloatingPaw : MonoBehaviour
{
    [SerializeField] Vector2 sizeRange = new Vector2(60f, 120f);
    [SerializeField] Vector2 speedRange = new Vector2(35f, 85f);      // piksel per detik
    [SerializeField] Vector2 wobbleRange = new Vector2(18f, 45f);     // lebar goyang ke samping
    [SerializeField] Vector2 alphaRange = new Vector2(0.22f, 0.4f);
    [SerializeField] float swayDegrees = 14f;
    [SerializeField, Range(0.05f, 0.4f)] float fadeZone = 0.15f;      // porsi tinggi layar untuk memudar masuk/keluar

    RectTransform _rt;
    RectTransform _area;
    Image _image;
    float _x, _y, _speed, _wobble, _wobbleFreq, _phase, _baseRot, _alpha;

    void Awake()
    {
        _rt = (RectTransform)transform;
        _image = GetComponent<Image>();
        _area = _rt.parent as RectTransform;
    }

    void OnEnable() => Respawn(true);

    void Respawn(bool anywhere)
    {
        Rect a = _area != null ? _area.rect : new Rect(-960, -540, 1920, 1080);
        float size = Random.Range(sizeRange.x, sizeRange.y);
        _rt.sizeDelta = new Vector2(size, size);
        _x = Random.Range(a.xMin + size, a.xMax - size);
        _y = anywhere ? Random.Range(a.yMin, a.yMax) : a.yMin - size;
        _speed = Random.Range(speedRange.x, speedRange.y);
        _wobble = Random.Range(wobbleRange.x, wobbleRange.y);
        _wobbleFreq = Random.Range(0.4f, 0.9f);
        _phase = Random.Range(0f, Mathf.PI * 2f);
        _baseRot = Random.Range(-30f, 30f);
        _alpha = Random.Range(alphaRange.x, alphaRange.y);
    }

    void Update()
    {
        Rect a = _area != null ? _area.rect : new Rect(-960, -540, 1920, 1080);
        float size = _rt.sizeDelta.x;
        _y += _speed * Time.unscaledDeltaTime;
        if (_y > a.yMax + size) Respawn(false);

        float t = Time.unscaledTime * _wobbleFreq + _phase;
        _rt.anchoredPosition = new Vector2(_x + Mathf.Sin(t) * _wobble, _y);
        _rt.localRotation = Quaternion.Euler(0f, 0f, _baseRot + Mathf.Sin(t * 0.8f) * swayDegrees);

        float u = Mathf.InverseLerp(a.yMin, a.yMax, _y);
        float fade = Mathf.Clamp01(u / fadeZone) * Mathf.Clamp01((1f - u) / fadeZone);
        if (_image != null)
        {
            var c = _image.color;
            c.a = _alpha * fade;
            _image.color = c;
        }
    }
}
