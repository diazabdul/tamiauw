using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Intro tiap ronde: kartu peran selesai -> (ronde 1: kamera fly-in + banner level, efek dunia menyala)
// -> bola muncul dengan efek -> hitung mundur 3-2-1-GO -> kontrol dibuka. Semua dibuat lewat kode.
// Spasi/konfirmasi mempercepat fly-in dan banner, tapi hitung mundur dan efek bola tetap jalan.
public class RoundIntro : MonoBehaviour
{
    const float FlyInTime = 1.9f;
    const float CountStep = 0.75f;

    static readonly Color Mint = new Color(0.55f, 0.82f, 0.70f);
    static readonly Color Cream = new Color(0.97f, 0.93f, 0.82f);
    static readonly Color Ink = new Color(0.20f, 0.17f, 0.24f);
    static readonly Color Gold = new Color(1f, 0.80f, 0.35f);

    Coroutine _routine;
    Camera _cam;
    Vector3 _camPos; Quaternion _camRot; float _camFov; bool _camSaved;
    Canvas _canvas;
    TMP_Text _count, _title, _sub;
    CanvasGroup _bannerGroup;
    RectTransform _bannerRt;
    Renderer _ballRenderer;
    bool _ballWasOn = true;

    public bool Running => _routine != null;

    public void Run(MonoBehaviour owner, GameObject ball, bool firstRound, LevelData level, int round, int totalRounds,
                    Func<bool> skipPressed, Action onGo)
    {
        Cancel();
        _routine = StartCoroutine(Sequence(ball, firstRound, level, round, totalRounds, skipPressed, onGo));
    }

    public void Cancel()
    {
        if (_routine != null) { StopCoroutine(_routine); _routine = null; }
        RestoreCamera();
        if (_ballRenderer != null) { _ballRenderer.enabled = _ballWasOn; _ballRenderer = null; }
        if (_canvas != null) _canvas.gameObject.SetActive(false);
    }

    void OnDisable() { Cancel(); }

    // ------------------------------------------------------------------
    IEnumerator Sequence(GameObject ball, bool firstRound, LevelData level, int round, int totalRounds,
                         Func<bool> skipPressed, Action onGo)
    {
        EnsureUi();
        _canvas.gameObject.SetActive(true);
        _count.gameObject.SetActive(false);
        _bannerGroup.alpha = 0f;

        _ballRenderer = ball.GetComponent<Renderer>();
        if (_ballRenderer != null) { _ballWasOn = _ballRenderer.enabled; _ballRenderer.enabled = false; }

        // Jeda satu frame supaya tekanan Spasi yang menutup kartu tidak langsung menjadi "skip".
        yield return null;

        if (firstRound)
        {
            yield return FlyIn(level, round, totalRounds, skipPressed);
        }
        else
        {
            SetBanner(null, "RONDE " + round + " / " + totalRounds, 0f);
            yield return Banner(0.9f);
        }

        // Bola muncul
        BallSpawnFx.Play(ball, true);
        _ballWasOn = true;
        yield return new WaitForSeconds(0.55f);

        // Hitung mundur
        string[] nums = { "3", "2", "1" };
        for (int i = 0; i < nums.Length; i++)
        {
            Sfx.Play(SfxId.RoundTick, 1f, 1f + i * 0.12f);
            yield return CountPop(nums[i], i == 2 ? Gold : Mint, 1.0f, CountStep);
        }

        // GO: kontrol dibuka di sini
        _ballRenderer = null;
        onGo?.Invoke();
        yield return CountPop("GO!", Gold, 1.35f, 0.55f);

        _count.gameObject.SetActive(false);
        _canvas.gameObject.SetActive(false);
        _routine = null;
    }

    IEnumerator FlyIn(LevelData level, int round, int totalRounds, Func<bool> skipPressed)
    {
        _cam = Camera.main;
        if (_cam != null)
        {
            _camPos = _cam.transform.position; _camRot = _cam.transform.rotation; _camFov = _cam.fieldOfView; _camSaved = true;
        }

        // Efek dunia pamer: debu berkilau + kompor menyala sebentar
        Sparkles();
        for (int i = 0; i < StoveTrap.All.Count; i++) StoveTrap.All[i].Activate();
        StoveSfx.PlayFlyby();

        string diff = "";
        if (level != null && !string.IsNullOrEmpty(level.description))
        {
            int dot = level.description.IndexOf('.');
            string first = dot > 0 ? level.description.Substring(0, dot) : "";
            if (first == "Mudah" || first == "Sulit") diff = first + "  |  ";
        }
        string skill = level != null && level.skillsEnabled ? "Skill aktif" : "Tanpa skill";
        SetBanner(level != null ? level.levelName.ToUpperInvariant() : "LEVEL", diff + skill, 0f);

        float t = 0f;
        bool skipped = false;
        while (t < FlyInTime && !skipped)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / FlyInTime);
            ApplyFly(k);
            ApplyBanner(t);
            if (skipPressed != null && skipPressed()) skipped = true;
            yield return null;
        }
        ApplyFly(1f);
        RestoreCamera();

        // Banner keluar dengan cepat
        float o = 0f;
        while (o < 0.25f)
        {
            o += Time.deltaTime;
            _bannerGroup.alpha = Mathf.Min(_bannerGroup.alpha, 1f - o / 0.25f);
            yield return null;
        }
        _bannerGroup.alpha = 0f;
    }

    void ApplyFly(float k)
    {
        if (_cam == null || !_camSaved) return;
        float e = k * k * k * (k * (k * 6f - 15f) + 10f);          // smootherstep
        Vector3 startPos = _camPos + new Vector3(11f, 9f, 11f);
        Quaternion startRot = _camRot * Quaternion.Euler(-9f, 26f, 7f);
        Vector3 pos = Vector3.Lerp(startPos, _camPos, e);
        pos += Vector3.right * Mathf.Sin(e * Mathf.PI) * -3f;      // lengkung kecil di tengah jalur
        _cam.transform.position = pos;
        _cam.transform.rotation = Quaternion.Slerp(startRot, _camRot, e);
        _cam.fieldOfView = Mathf.Lerp(_camFov + 14f, _camFov, e);
    }

    void RestoreCamera()
    {
        if (_cam != null && _camSaved)
        {
            _cam.transform.position = _camPos;
            _cam.transform.rotation = _camRot;
            _cam.fieldOfView = _camFov;
        }
        _camSaved = false;
    }

    void Sparkles()
    {
        Vector3 center = Vector3.zero;
        var surface = FindObjectOfType<TableSurface>();
        if (surface != null) center = surface.transform.TransformPoint(new Vector3(0f, surface.surfaceHeight + 0.5f, 0f));
        var go = new GameObject("DebuPamer");
        go.transform.position = center;
        var ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.duration = FlyInTime;
        main.loop = false;
        main.playOnAwake = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 2.2f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.3f, 0.9f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.22f);
        main.startColor = new ParticleSystem.MinMaxGradient(Mint, Cream);
        main.maxParticles = 220;
        main.gravityModifier = -0.05f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var em = ps.emission;
        em.rateOverTime = 110f;
        var sh = ps.shape;
        sh.shapeType = ParticleSystemShapeType.Box;
        sh.scale = new Vector3(22f, 0.5f, 14f);
        var col = ps.colorOverLifetime;
        col.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                  new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.9f, 0.3f), new GradientAlphaKey(0f, 1f) });
        col.color = g;
        var rend = go.GetComponent<ParticleSystemRenderer>();
        rend.material = new Material(Shader.Find("Sprites/Default"));
        ps.Play();
        Destroy(go, FlyInTime + 3f);
    }

    // ------------------------------------------------------------------ UI
    void SetBanner(string title, string sub, float a)
    {
        _title.text = title ?? "";
        _title.gameObject.SetActive(!string.IsNullOrEmpty(title));
        _sub.text = sub ?? "";
        _bannerGroup.alpha = a;
    }

    void ApplyBanner(float t)
    {
        // masuk 0.35 s, tahan, mulai keluar di 0.3 s terakhir
        float inK = Mathf.Clamp01(t / 0.35f);
        float outK = Mathf.Clamp01((FlyInTime - t) / 0.3f);
        float a = Mathf.Min(inK, outK);
        _bannerGroup.alpha = a;
        float slide = (1f - (1f - inK) * (1f - inK)) ;
        _bannerRt.anchoredPosition = new Vector2(Mathf.Lerp(-260f, 0f, slide), 120f);
    }

    IEnumerator Banner(float time)
    {
        float t = 0f;
        while (t < time)
        {
            t += Time.deltaTime;
            float inK = Mathf.Clamp01(t / 0.2f);
            float outK = Mathf.Clamp01((time - t) / 0.2f);
            _bannerGroup.alpha = Mathf.Min(inK, outK);
            _bannerRt.anchoredPosition = new Vector2(0f, 120f);
            yield return null;
        }
        _bannerGroup.alpha = 0f;
    }

    IEnumerator CountPop(string text, Color color, float size, float duration)
    {
        _count.gameObject.SetActive(true);
        _count.text = text;
        _count.color = color;
        var rt = _count.rectTransform;
        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / duration);
            // membal: 0 -> 1.25 -> 1, lalu pelan membesar sambil memudar
            float s;
            if (k < 0.18f) s = Mathf.Lerp(0.3f, 1.25f, k / 0.18f);
            else if (k < 0.32f) s = Mathf.Lerp(1.25f, 1f, (k - 0.18f) / 0.14f);
            else s = Mathf.Lerp(1f, 1.15f, (k - 0.32f) / 0.68f);
            rt.localScale = Vector3.one * s * size;
            float a = k < 0.7f ? 1f : 1f - (k - 0.7f) / 0.3f;
            Color c = color; c.a = a;
            _count.color = c;
            yield return null;
        }
    }

    void EnsureUi()
    {
        if (_canvas != null) return;

        TMP_FontAsset font = null;
        foreach (var t in FindObjectsOfType<TMP_Text>(true))
            if (t != null && t.font != null) { font = t.font; break; }

        var cgo = new GameObject("IntroCanvas", typeof(RectTransform));
        cgo.transform.SetParent(transform, false);
        _canvas = cgo.AddComponent<Canvas>();
        _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        _canvas.sortingOrder = 500;
        var scaler = cgo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        _count = MakeText("Hitung", cgo.transform, font, 380f, Cream, new Vector2(0f, 0f), new Vector2(1200f, 600f));
        _count.fontStyle = FontStyles.Bold;

        var bgo = new GameObject("Banner", typeof(RectTransform));
        bgo.transform.SetParent(cgo.transform, false);
        _bannerRt = bgo.GetComponent<RectTransform>();
        _bannerRt.sizeDelta = new Vector2(1400f, 260f);
        _bannerRt.anchoredPosition = new Vector2(0f, 120f);
        _bannerGroup = bgo.AddComponent<CanvasGroup>();
        _bannerGroup.interactable = false;
        _bannerGroup.blocksRaycasts = false;
        _title = MakeText("Judul", bgo.transform, font, 150f, Cream, new Vector2(0f, 50f), new Vector2(1400f, 180f));
        _title.fontStyle = FontStyles.Bold;
        _sub = MakeText("Sub", bgo.transform, font, 64f, Mint, new Vector2(0f, -70f), new Vector2(1400f, 100f));
    }

    static TMP_Text MakeText(string name, Transform parent, TMP_FontAsset font, float size, Color color, Vector2 pos, Vector2 box)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = box;
        var t = go.AddComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.fontSize = size;
        t.alignment = TextAlignmentOptions.Center;
        t.color = color;
        t.raycastTarget = false;
        t.enableWordWrapping = false;
        t.outlineWidth = 0.28f;
        t.outlineColor = new Color32(51, 43, 61, 255);
        return t;
    }
}
