using UnityEngine;
using UnityEngine.UI;

// Kucing yang sesekali mengintip dari tepi bawah layar: naik, bertahan sebentar sambil bergoyang, lalu turun lagi.
// Kucing dan sisi (kiri/kanan) dipilih acak tiap kali. Memakai potret CatDefinition dan waktu tanpa skala.
[RequireComponent(typeof(Image))]
public class PeekingCat : MonoBehaviour
{
    [SerializeField] CatDefinition[] cats;
    [SerializeField] float size = 380f;
    [Tooltip("Jarak horizontal dari tengah layar ke tempat kucing mengintip.")]
    [SerializeField] float sideOffset = 700f;
    [Tooltip("Seberapa tinggi kucing naik dari tepi bawah (px, dihitung ke pusat gambar).")]
    [SerializeField] float peekHeight = 40f;
    [SerializeField] Vector2 waitRange = new Vector2(4f, 9f);
    [SerializeField] float riseTime = 0.6f;
    [SerializeField] Vector2 holdRange = new Vector2(2.2f, 3.5f);
    [SerializeField] float sinkTime = 0.45f;
    [SerializeField] float tiltDegrees = 12f;

    RectTransform _rt;
    Image _image;
    float _x, _hiddenY, _tilt, _phase, _wobbleSeed;
    float _stageStart, _stageLength;
    int _stage; // 0 = menunggu, 1 = naik, 2 = bertahan, 3 = turun
    float _holdLength;

    void Awake()
    {
        _rt = (RectTransform)transform;
        _image = GetComponent<Image>();
    }

    void OnEnable()
    {
        _rt.sizeDelta = new Vector2(size, size);
        _hiddenY = -size * 0.62f;
        _image.enabled = false;
        BeginWait();
    }

    void BeginWait()
    {
        _stage = 0;
        _stageStart = Time.unscaledTime;
        _stageLength = Random.Range(waitRange.x, waitRange.y);
        _image.enabled = false;
    }

    void BeginRise()
    {
        _stage = 1;
        _stageStart = Time.unscaledTime;
        _stageLength = riseTime;

        Sprite s = null;
        if (cats != null && cats.Length > 0)
        {
            var cat = cats[Random.Range(0, cats.Length)];
            if (cat != null) s = cat.Portrait(CatExpression.Normal);
        }
        if (s == null) { BeginWait(); return; }
        _image.sprite = s;
        _image.preserveAspect = true;

        bool left = Random.value < 0.5f;
        _x = left ? -sideOffset : sideOffset;
        _tilt = left ? -tiltDegrees : tiltDegrees;   // miring ke arah tengah layar
        _holdLength = Random.Range(holdRange.x, holdRange.y);
        _phase = Random.Range(0f, 6.28f);
        _image.enabled = true;
    }

    void Update()
    {
        float t = Time.unscaledTime - _stageStart;
        float y;
        switch (_stage)
        {
            case 0:
                if (t >= _stageLength) BeginRise();
                return;
            case 1:
                y = Mathf.LerpUnclamped(_hiddenY, peekHeight, EaseOutBack(Mathf.Clamp01(t / _stageLength)));
                if (t >= _stageLength) { _stage = 2; _stageStart = Time.unscaledTime; _stageLength = _holdLength; }
                break;
            case 2:
                y = peekHeight + Mathf.Sin(Time.unscaledTime * 2.2f + _phase) * 6f;
                if (t >= _stageLength) { _stage = 3; _stageStart = Time.unscaledTime; _stageLength = sinkTime; }
                break;
            default:
                float k = Mathf.Clamp01(t / _stageLength);
                y = Mathf.Lerp(peekHeight, _hiddenY, k * k);
                if (t >= _stageLength) { BeginWait(); return; }
                break;
        }
        _rt.anchoredPosition = new Vector2(_x, y);
        _rt.localRotation = Quaternion.Euler(0f, 0f, _tilt + Mathf.Sin(Time.unscaledTime * 1.6f + _phase) * 3f);
    }

    static float EaseOutBack(float x)
    {
        const float c1 = 1.70158f, c3 = c1 + 1f;
        float u = x - 1f;
        return 1f + c3 * u * u * u + c1 * u * u;
    }
}
