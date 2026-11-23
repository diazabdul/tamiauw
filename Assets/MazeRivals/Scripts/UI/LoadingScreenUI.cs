using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Layar loading bergaya Mint & Krem: judul level, bar yang diisi dengan kecepatan "wajar" (bukan kecepatan muat asli),
// dua kucing berlari di atas bar, dan kartu tips yang berganti. Tampilannya ada di prefab Resources/UI/LoadingScreen
// (edit langsung di Unity); skrip ini hanya mengisi teks, menggerakkan bar, dan mengatur waktu.
// Lama loading level diacak antara minSeconds dan maxSeconds supaya tidak terasa disengaja. Memakai waktu tanpa skala.
public class LoadingScreenUI : MonoBehaviour
{
    const string ResourcePath = "UI/LoadingScreen";

    [Header("Referensi")]
    [SerializeField] CanvasGroup group;
    [SerializeField] RectTransform track;
    [SerializeField] RectTransform fill;      // lebar isi = anchorMax.x
    [SerializeField] RectTransform runnerA;
    [SerializeField] RectTransform runnerB;
    [SerializeField] Image runnerAImage;
    [SerializeField] Image runnerBImage;
    [SerializeField] TMP_Text title;
    [SerializeField] TMP_Text info;
    [SerializeField] TMP_Text tipText;
    [SerializeField] RectTransform tipCard;

    [Header("Waktu (detik)")]
    [SerializeField] float minSeconds = 3f;
    [SerializeField] float maxSeconds = 5f;
    [SerializeField] float quickSeconds = 0.8f;   // kembali ke menu / muat langsung dari editor
    [SerializeField] float fadeTime = 0.25f;
    [SerializeField] float tipInterval = 2.2f;

    [Header("Tips (bahasa Inggris)")]
    [SerializeField]
    string[] tips =
    {
        "Tilt the table to steer the ball away from the holes.",
        "Boost pads speed the ball up. Keep control when you hit one!",
        "Oil slicks make the ball slide. Take it slow.",
        "On skill levels, the Table player can light the stoves.",
        "Don't touch a hot stove. The ball will burn!",
        "The fastest ball to the flag wins the round.",
        "Roles swap every round. Best of 4 wins.",
    };

    float _duration;
    float _displayed;
    readonly List<Vector2> _curve = new List<Vector2>();   // x = waktu (0..1), y = progres (0..0.9)
    float _tipTimer;
    int _tipIndex;
    float _shownAt;
    bool _active;

    public static LoadingScreenUI Create(Transform parent)
    {
        var prefab = Resources.Load<LoadingScreenUI>(ResourcePath);
        if (prefab == null) return null;
        var inst = Instantiate(prefab, parent);
        inst.name = "LoadingScreen";
        inst.gameObject.SetActive(false);
        return inst;
    }

    // ---------- alur yang dipanggil GameSceneLoader ----------

    public bool Fast { get; set; }

    // Lama loading untuk kali ini (acak di antara batas, atau singkat).
    public float PickDuration(bool quick) => quick ? quickSeconds : Random.Range(Mathf.Min(minSeconds, maxSeconds), Mathf.Max(minSeconds, maxSeconds));

    public IEnumerator Show(string titleText, string infoText, CatDefinition catA, CatDefinition catB, float duration, bool showTips)
    {
        _duration = Mathf.Max(0.1f, duration);
        _displayed = 0f;
        BuildCurve();

        if (title != null) title.text = titleText;
        if (info != null) { info.text = infoText; info.gameObject.SetActive(!string.IsNullOrEmpty(infoText)); }
        SetRunner(runnerAImage, catA);
        SetRunner(runnerBImage, catB);
        if (tipCard != null) tipCard.gameObject.SetActive(showTips);
        _tipIndex = tips != null && tips.Length > 0 ? Random.Range(0, tips.Length) : 0;
        _tipTimer = 0f;
        ApplyTip();

        ApplyProgress(0f, 0f);
        gameObject.SetActive(true);
        _active = true;
        _shownAt = Time.unscaledTime;
        yield return Fade(0f, 1f);
    }

    // elapsed = detik sejak loading dimulai. Mengembalikan true kalau bar boleh selesai (waktu habis dan muat asli siap).
    public bool Tick(float elapsed, bool realReady)
    {
        float target = Curve(elapsed / _duration);
        if (!realReady) target = Mathf.Min(target, 0.9f);
        if (elapsed >= _duration && !realReady) target = Mathf.Max(target, 0.9f);
        _displayed = Mathf.MoveTowards(_displayed, target, Time.unscaledDeltaTime * 1.4f);
        ApplyProgress(_displayed, elapsed);
        return realReady && elapsed >= _duration;
    }

    public IEnumerator Complete()
    {
        float t = 0f;
        float from = _displayed;
        while (t < 0.3f)
        {
            t += Time.unscaledDeltaTime;
            _displayed = Mathf.Lerp(from, 1f, t / 0.3f);
            ApplyProgress(_displayed, Time.unscaledTime - _shownAt);
            yield return null;
        }
        _displayed = 1f;
        ApplyProgress(1f, Time.unscaledTime - _shownAt);
    }

    public IEnumerator Hide()
    {
        yield return Fade(1f, 0f);
        _active = false;
        gameObject.SetActive(false);
    }

    // ---------- animasi ----------

    void Update()
    {
        if (!_active) return;
        if (tips != null && tips.Length > 1 && tipText != null)
        {
            _tipTimer += Time.unscaledDeltaTime;
            if (_tipTimer >= tipInterval)
            {
                _tipTimer = 0f;
                _tipIndex = (_tipIndex + 1) % tips.Length;
                ApplyTip();
            }
            // tip memudar masuk di awal tiap pergantian
            var c = tipText.color; c.a = Mathf.Clamp01(_tipTimer / 0.25f); tipText.color = c;
        }
    }

    void ApplyTip()
    {
        if (tipText == null || tips == null || tips.Length == 0) return;
        tipText.text = tips[_tipIndex % tips.Length];
        var c = tipText.color; c.a = 0f; tipText.color = c;
    }

    void ApplyProgress(float p, float time)
    {
        if (fill != null) fill.anchorMax = new Vector2(Mathf.Clamp01(p), 1f);
        if (track != null)
        {
            float w = track.rect.width;
            Place(runnerA, w * p, time, 0f);
            Place(runnerB, Mathf.Max(0f, w * p - 130f), time, 1.7f);
        }
    }

    // Kucing berlari di atas bar: ikut kepala isi, dengan lompatan kecil.
    void Place(RectTransform runner, float x, float time, float phase)
    {
        if (runner == null) return;
        float hop = Mathf.Abs(Mathf.Sin(time * 9f + phase)) * 22f;
        runner.anchoredPosition = new Vector2(x, hop);
        runner.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(time * 9f + phase) * 6f);
    }

    static void SetRunner(Image img, CatDefinition cat)
    {
        if (img == null) return;
        Sprite s = cat != null ? cat.portraitNormal : null;
        img.sprite = s;
        img.gameObject.SetActive(s != null);
    }

    // Kurva progres acak: beberapa titik naik, jeda sebentar, lalu lanjut, supaya terasa organik.
    void BuildCurve()
    {
        _curve.Clear();
        int n = Random.Range(4, 7);
        var times = new List<float>();
        var vals = new List<float>();
        for (int i = 0; i < n; i++) { times.Add(Random.Range(0.08f, 0.95f)); vals.Add(Random.Range(0.05f, 0.9f)); }
        times.Sort(); vals.Sort();
        _curve.Add(new Vector2(0f, 0f));
        for (int i = 0; i < n; i++) _curve.Add(new Vector2(times[i], vals[i]));
        _curve.Add(new Vector2(1f, 0.9f));
    }

    float Curve(float t)
    {
        if (_curve.Count == 0) return Mathf.Clamp01(t) * 0.9f;
        t = Mathf.Clamp01(t);
        for (int i = 1; i < _curve.Count; i++)
        {
            if (t <= _curve[i].x)
            {
                var a = _curve[i - 1]; var b = _curve[i];
                float span = Mathf.Max(0.0001f, b.x - a.x);
                float k = Mathf.SmoothStep(0f, 1f, (t - a.x) / span);
                return Mathf.Lerp(a.y, b.y, k);
            }
        }
        return 0.9f;
    }

    IEnumerator Fade(float from, float to)
    {
        float t = 0f;
        while (t < fadeTime)
        {
            t += Time.unscaledDeltaTime;
            if (group != null) group.alpha = Mathf.Lerp(from, to, Mathf.Clamp01(t / fadeTime));
            yield return null;
        }
        if (group != null) group.alpha = to;
    }
}
