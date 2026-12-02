using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Selebrasi sebelum layar peran / hasil match muncul. HUD memudar keluar selama selebrasi.
//  - Ronde (~1,6 s): gerak lambat sekilas, konfeti, banner "BALL/TABLE WINS THE ROUND!", kamera mendorong ke kucing pemenang.
//  - Akhir match (~5 s): kilatan, vignette, lampu sorot ke pemenang (adegan meredup), kamera mendekat sambil mengorbit pelan,
//    kucing pemenang melompat dan berputar dengan mahkota, meriam konfeti, tiga kembang api, sinar emas dan banner "WINNER!".
// Tombol konfirmasi melewati selebrasi (setelah jeda singkat). Banner dari prefab Resources/UI/RoundCelebration.
public class RoundCelebration : MonoBehaviour
{
    public struct Info
    {
        public bool matchEnd;
        public bool winnerIsBallCat;   // kucing pemenang adalah kucing bola (bukan kucing meja)
        public string winnerName;
        public string scoreText;       // mis. "4 - 2" (akhir match)
        public Color accent;
        public string headline;        // kosong = otomatis
    }

    static readonly Color[] Palette =
    {
        new Color(1f, 0.82f, 0.25f), new Color(1f, 0.54f, 0.12f), new Color(1f, 0.35f, 0.54f),
        new Color(0.18f, 0.77f, 0.91f), new Color(0.55f, 0.82f, 0.70f), new Color(1f, 0.96f, 0.90f)
    };

    Coroutine _routine;
    RoundCelebrationUI _ui;
    Camera _cam;
    Vector3 _camPos; Quaternion _camRot; float _camFov, _camOrtho; bool _camSaved;
    readonly List<GameObject> _spawned = new List<GameObject>();
    readonly List<LightState> _lights = new List<LightState>();
    float _ambientBase; bool _ambientSaved;
    GameObject _spot;
    Transform _crown;
    CatPose _winner, _loser;

    struct LightState { public Light light; public float intensity; }
    class CatPose { public Transform root, model; public Vector3 rootPos; public Quaternion modelRot; }

    public bool Running => _routine != null;

    public void Run(Info info, Func<bool> skipPressed, Action<float> setTimeScale, Action<float> setHudAlpha, Action onDone)
    {
        Cancel();
        _routine = StartCoroutine(Sequence(info, skipPressed, setTimeScale, setHudAlpha, onDone));
    }

    public void Cancel()
    {
        if (_routine != null) { StopCoroutine(_routine); _routine = null; }
        Cleanup();
    }

    void OnDisable() { Cancel(); }

    // ------------------------------------------------------------------
    IEnumerator Sequence(Info info, Func<bool> skipPressed, Action<float> setTimeScale, Action<float> setHudAlpha, Action onDone)
    {
        bool grand = info.matchEnd;
        float total = grand ? 5.0f : 1.6f;
        float slowTime = grand ? 0.9f : 0.5f;
        float slowScale = grand ? 0.25f : 0.35f;
        float move = grand ? 0.28f : 0.12f;
        float zoom = grand ? 1.5f : 1.18f;
        float skipAfter = grand ? 1.5f : 0.5f;

        EnsureUi();
        SetupBanner(info);
        Vector3 focus = FindFocus(info);
        SaveCamera();
        FindCats(info);
        _spawned.Add(SpawnConfetti(grand));
        if (grand)
        {
            SetupLighting(focus);
            _crown = SpawnCrown();
        }

        bool cannons = false; int fireworks = 0;
        float t = 0f;
        setTimeScale?.Invoke(slowScale);
        while (t < total)
        {
            t += Time.unscaledDeltaTime;
            if (t >= slowTime) setTimeScale?.Invoke(1f);

            float hud = 1f - Mathf.Clamp01(t / 0.2f);
            setHudAlpha?.Invoke(hud);

            float easeIn = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / (grand ? 0.9f : 0.55f)));
            float ease = easeIn * Mathf.Clamp01((total - t) / 0.35f);
            ApplyCamera(focus, ease, move, zoom, grand ? 12f * Mathf.SmoothStep(0f, 1f, t / total) : 0f);

            if (grand)
            {
                AnimateLighting(ease);
                AnimateCats(t);
                AnimateCrown(t);
                if (!cannons && t >= 0.7f) { cannons = true; FireCannons(); Sfx.Play(SfxId.RoundWin); }
                float[] times = { 1.5f, 2.2f, 2.9f };
                if (fireworks < times.Length && t >= times[fireworks]) { SpawnFirework(fireworks, focus); fireworks++; }
                AnimateGrandUi(t, total);
            }
            AnimateBanner(t, total, grand);

            if (t > skipAfter && skipPressed != null && skipPressed()) break;
            yield return null;
        }

        setTimeScale?.Invoke(1f);
        Cleanup();
        _routine = null;
        onDone?.Invoke();
    }

    void Cleanup()
    {
        RestoreCamera();
        RestoreLighting();
        RestoreCats();
        foreach (var go in _spawned)
            if (go != null) Destroy(go, go.GetComponent<ParticleSystem>() != null ? 2f : 0f);   // sisa konfeti jatuh dulu
        _spawned.Clear();
        if (_spot != null) Destroy(_spot);
        _spot = null;
        if (_crown != null) Destroy(_crown.gameObject);
        _crown = null;
        if (_ui != null)
        {
            _ui.gameObject.SetActive(false);
            if (_ui.Flash != null) SetAlpha(_ui.Flash, 0f);
            if (_ui.Vignette != null) SetAlpha(_ui.Vignette, 0f);
            if (_ui.Rays != null) SetAlpha(_ui.Rays, 0f);
        }
    }

    // ------------------------------------------------------------------ kamera
    void SaveCamera()
    {
        _cam = Camera.main;
        if (_cam == null) return;
        _camPos = _cam.transform.position; _camRot = _cam.transform.rotation;
        _camFov = _cam.fieldOfView; _camOrtho = _cam.orthographicSize; _camSaved = true;
    }

    void ApplyCamera(Vector3 focus, float ease, float move, float zoom, float orbitDeg)
    {
        if (_cam == null || !_camSaved) return;
        Vector3 offset = _camPos - focus;
        offset = Quaternion.AngleAxis(orbitDeg * ease, Vector3.up) * offset;
        Vector3 pos = focus + offset;
        pos = Vector3.Lerp(_camPos, pos, 1f) ;
        Vector3 toFocus = focus - pos;
        _cam.transform.position = pos + toFocus * move * ease;
        if (toFocus.sqrMagnitude > 0.001f)
            _cam.transform.rotation = Quaternion.Slerp(_camRot, Quaternion.LookRotation(focus - _cam.transform.position), 0.35f * ease);
        float z = Mathf.Lerp(1f, zoom, ease);
        if (_cam.orthographic) _cam.orthographicSize = _camOrtho / z;
        else _cam.fieldOfView = Mathf.Atan(Mathf.Tan(_camFov * 0.5f * Mathf.Deg2Rad) / z) * 2f * Mathf.Rad2Deg;
    }

    void RestoreCamera()
    {
        if (_cam != null && _camSaved)
        {
            _cam.transform.SetPositionAndRotation(_camPos, _camRot);
            _cam.fieldOfView = _camFov;
            _cam.orthographicSize = _camOrtho;
        }
        _camSaved = false;
    }

    Vector3 FindFocus(Info info)
    {
        foreach (var cat in FindObjectsOfType<CatFx>())
        {
            if (cat == null || cat.ballCat != info.winnerIsBallCat || !cat.gameObject.activeInHierarchy) continue;
            var r = cat.GetComponentInChildren<Renderer>();
            return r != null ? r.bounds.center : cat.transform.position + Vector3.up * 2f;
        }
        return TableCenter();
    }

    static Vector3 TableCenter()
    {
        var surface = FindObjectOfType<TableSurface>();
        return surface != null ? surface.PlaneToWorld(Vector2.zero, 0.5f) : Vector3.zero;
    }

    // ------------------------------------------------------------------ kucing
    void FindCats(Info info)
    {
        _winner = _loser = null;
        foreach (var cat in FindObjectsOfType<CatFx>())
        {
            if (cat == null || !cat.gameObject.activeInHierarchy) continue;
            var pose = new CatPose { root = cat.transform, model = cat.model, rootPos = cat.transform.localPosition };
            if (cat.model != null) pose.modelRot = cat.model.localRotation;
            if (cat.ballCat == info.winnerIsBallCat) _winner = pose; else _loser = pose;
        }
    }

    static Vector3 ToLocal(Transform t, Vector3 world) => t.parent != null ? t.parent.InverseTransformVector(world) : world;

    void AnimateCats(float t)
    {
        // Pemenang melompat dan berputar mulai 0.8 s; yang kalah turun sedikit (lemas).
        if (_winner != null && _winner.root != null)
        {
            float k = t - 0.8f;
            if (k > 0f)
            {
                float hop = Mathf.Abs(Mathf.Sin(k * 5.5f)) * 1.1f * Mathf.Clamp01(1f - (k - 2.4f) / 1.2f);
                _winner.root.localPosition = _winner.rootPos + ToLocal(_winner.root, Vector3.up * hop);
                if (_winner.model != null)
                    _winner.model.localRotation = _winner.modelRot * Quaternion.AngleAxis(Mathf.Clamp01(k / 1.1f) * 360f, Vector3.up);
            }
        }
        if (_loser != null && _loser.root != null)
        {
            float sink = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - 0.8f) / 0.6f)) * 0.35f;
            _loser.root.localPosition = _loser.rootPos + ToLocal(_loser.root, Vector3.down * sink);
        }
    }

    void RestoreCats()
    {
        foreach (var c in new[] { _winner, _loser })
        {
            if (c == null || c.root == null) continue;
            c.root.localPosition = c.rootPos;
            if (c.model != null) c.model.localRotation = c.modelRot;
        }
        _winner = _loser = null;
    }

    // ------------------------------------------------------------------ cahaya
    void SetupLighting(Vector3 focus)
    {
        _lights.Clear();
        foreach (var l in FindObjectsOfType<Light>())
            if (l != null && l.enabled && l.type == LightType.Directional) _lights.Add(new LightState { light = l, intensity = l.intensity });
        _ambientBase = RenderSettings.ambientIntensity; _ambientSaved = true;

        _spot = new GameObject("SorotPemenang");
        var l2 = _spot.AddComponent<Light>();
        l2.type = LightType.Spot;
        l2.spotAngle = 38f;
        l2.range = 40f;
        l2.color = new Color(1f, 0.92f, 0.7f);
        l2.intensity = 0f;
        l2.shadows = LightShadows.None;
        _spot.transform.position = focus + new Vector3(0f, 12f, -1.5f);
        _spot.transform.rotation = Quaternion.LookRotation(focus - _spot.transform.position);
    }

    void AnimateLighting(float ease)
    {
        foreach (var s in _lights) if (s.light != null) s.light.intensity = Mathf.Lerp(s.intensity, s.intensity * 0.35f, ease);
        if (_ambientSaved) RenderSettings.ambientIntensity = Mathf.Lerp(_ambientBase, _ambientBase * 0.5f, ease);
        if (_spot != null) _spot.GetComponent<Light>().intensity = Mathf.Lerp(0f, 7f, ease);
    }

    void RestoreLighting()
    {
        foreach (var s in _lights) if (s.light != null) s.light.intensity = s.intensity;
        _lights.Clear();
        if (_ambientSaved) RenderSettings.ambientIntensity = _ambientBase;
        _ambientSaved = false;
    }

    // ------------------------------------------------------------------ mahkota
    Transform SpawnCrown()
    {
        if (_winner == null || _winner.root == null) return null;
        var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
        go.name = "MahkotaPemenang";
        Destroy(go.GetComponent<Collider>());
        var rend = go.GetComponent<Renderer>();
        rend.sharedMaterial = new Material(Shader.Find("Sprites/Default")) { mainTexture = CrownTexture() };
        rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        go.transform.localScale = Vector3.zero;
        _spawned.Add(go);
        return go.transform;
    }

    void AnimateCrown(float t)
    {
        if (_crown == null || _winner == null || _winner.root == null) return;
        var r = _winner.root.GetComponentInChildren<Renderer>();
        Vector3 top = r != null ? new Vector3(r.bounds.center.x, r.bounds.max.y, r.bounds.center.z) : _winner.root.position + Vector3.up * 4f;
        float k = Mathf.Clamp01((t - 1.0f) / 0.45f);
        float size = 2.4f * (k < 1f ? 1.2f * Mathf.Sin(k * Mathf.PI * 0.5f) : 1f);
        _crown.position = top + Vector3.up * (0.9f + 0.12f * Mathf.Sin(t * 4f));
        if (_cam != null) _crown.rotation = Quaternion.LookRotation(_cam.transform.forward, _cam.transform.up);
        _crown.localScale = new Vector3(size, size * 0.8f, 1f);
    }

    static Texture2D _crownTex;
    static Texture2D CrownTexture()
    {
        if (_crownTex != null) return _crownTex;
        const int w = 128, h = 100;
        var t = new Texture2D(w, h, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        var px = new Color[w * h];
        Color gold = new Color(1f, 0.82f, 0.25f), shade = new Color(0.95f, 0.62f, 0.12f), ink = new Color(0.17f, 0.12f, 0.25f);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float u = x / (float)(w - 1), v = y / (float)(h - 1);
                // tiga puncak: tinggi tepi bergelombang
                float peaks = 0.62f + 0.34f * Mathf.Abs(Mathf.Sin(u * Mathf.PI * 1.5f));
                bool body = v > 0.12f && v < (v < 0.32f ? 1f : peaks) && u > 0.05f && u < 0.95f && v < peaks;
                bool band = v > 0.12f && v < 0.30f && u > 0.05f && u < 0.95f;
                Color c = Color.clear;
                if (body || band)
                {
                    c = band ? shade : gold;
                    float edge = Mathf.Min(Mathf.Min(u - 0.05f, 0.95f - u), v - 0.12f);
                    if (edge < 0.025f) c = ink;
                }
                // permata di puncak
                foreach (float gx in new[] { 0.17f, 0.5f, 0.83f })
                {
                    float gy = 0.72f;
                    float dx = (u - gx) * 1.25f, dy = v - gy;
                    if (dx * dx + dy * dy < 0.0016f && v > 0.5f) c = new Color(1f, 0.35f, 0.54f);
                }
                px[y * w + x] = c;
            }
        t.SetPixels(px);
        t.Apply();
        _crownTex = t;
        return t;
    }

    // ------------------------------------------------------------------ banner dan UI layar
    void EnsureUi()
    {
        if (_ui != null) return;
        var prefab = Resources.Load<RoundCelebrationUI>("UI/RoundCelebration");
        if (prefab == null) return;
        _ui = Instantiate(prefab, transform);
        _ui.name = "CelebrationCanvas";
        if (_ui.Vignette != null && _ui.Vignette.sprite == null) _ui.Vignette.sprite = VignetteSprite();
        if (_ui.Rays != null && _ui.Rays.sprite == null) _ui.Rays.sprite = RaysSprite();
    }

    void SetupBanner(Info info)
    {
        if (_ui == null) return;
        _ui.gameObject.SetActive(true);
        _ui.Group.alpha = 0f;
        string head = !string.IsNullOrEmpty(info.headline) ? info.headline
            : info.matchEnd ? "WINNER!"
            : info.winnerIsBallCat ? "BALL WINS THE ROUND!" : "TABLE WINS THE ROUND!";
        _ui.Headline.text = head;
        _ui.Headline.maxVisibleCharacters = info.matchEnd ? 0 : 9999;
        string name = string.IsNullOrWhiteSpace(info.winnerName) ? "" : info.winnerName.Trim();
        if (_ui.Sub != null)
        {
            _ui.Sub.text = info.matchEnd && name.Length > 0 ? name + " wins the match!" : name;
            _ui.Sub.color = info.accent;
        }
        if (_ui.Score != null)
        {
            _ui.Score.gameObject.SetActive(info.matchEnd && !string.IsNullOrEmpty(info.scoreText));
            _ui.Score.text = info.scoreText ?? "";
        }
        if (_ui.Flash != null) SetAlpha(_ui.Flash, 0f);
        if (_ui.Vignette != null) SetAlpha(_ui.Vignette, 0f);
        if (_ui.Rays != null) SetAlpha(_ui.Rays, 0f);
        _lastShown = 0;
    }

    int _lastShown;

    void AnimateBanner(float t, float total, bool grand)
    {
        if (_ui == null) return;
        float start = grand ? 1.0f : 0.1f;
        float inK = Mathf.Clamp01((t - start) / 0.35f);
        float outK = Mathf.Clamp01((total - t) / 0.3f);
        _ui.Group.alpha = Mathf.Min(inK, outK);
        float s = inK < 1f ? Mathf.LerpUnclamped(0.5f, 1f, EaseOutBack(inK)) : 1f;
        _ui.Banner.localScale = Vector3.one * s;

        if (grand)
        {
            // huruf "WINNER!" muncul satu per satu
            int len = _ui.Headline.text.Length;
            int shown = Mathf.Clamp(Mathf.FloorToInt((t - (start + 0.15f)) / 0.12f) + 1, 0, len);
            _ui.Headline.maxVisibleCharacters = shown;
            if (shown > _lastShown) { Sfx.Play(SfxId.UiMove, 1f, 1f + shown * 0.08f); _lastShown = shown; }
        }
    }

    void AnimateGrandUi(float t, float total)
    {
        float fade = Mathf.Clamp01((total - t) / 0.35f);
        if (_ui == null) return;
        if (_ui.Flash != null) SetAlpha(_ui.Flash, Mathf.Clamp01(1f - t / 0.4f) * 0.9f);
        if (_ui.Vignette != null) SetAlpha(_ui.Vignette, Mathf.Clamp01(t / 0.9f) * 0.7f * fade);
        if (_ui.Rays != null)
        {
            SetAlpha(_ui.Rays, Mathf.Clamp01((t - 1.0f) / 0.6f) * 0.45f * fade);
            _ui.Rays.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -t * 14f);
        }
    }

    static void SetAlpha(UnityEngine.UI.Graphic g, float a) { var c = g.color; c.a = a; g.color = c; }

    static float EaseOutBack(float k)
    {
        const float c1 = 1.70158f, c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(k - 1f, 3f) + c1 * Mathf.Pow(k - 1f, 2f);
    }

    static Sprite _vig, _rays;
    static Sprite VignetteSprite()
    {
        if (_vig != null) return _vig;
        const int n = 128;
        var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                float r = Mathf.Sqrt(dx * dx + dy * dy) / 1.2f;
                float a = Mathf.SmoothStep(0.35f, 1f, Mathf.Clamp01(r));
                t.SetPixel(x, y, new Color(0.05f, 0.03f, 0.12f, a));
            }
        t.Apply();
        _vig = Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
        return _vig;
    }

    static Sprite RaysSprite()
    {
        if (_rays != null) return _rays;
        const int n = 256;
        var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float ang = Mathf.Atan2(dy, dx);
                float ray = Mathf.Clamp01(Mathf.Sin(ang * 12f) * 2f);
                float a = ray * Mathf.Clamp01(1f - r) * Mathf.Clamp01(r * 3f);
                t.SetPixel(x, y, new Color(1f, 0.88f, 0.4f, a));
            }
        t.Apply();
        _rays = Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
        return _rays;
    }

    // ------------------------------------------------------------------ partikel
    static ParticleSystem.MinMaxGradient ConfettiColors()
    {
        var grad = new Gradient { mode = GradientMode.Fixed };
        var keys = new GradientColorKey[Palette.Length];
        for (int i = 0; i < Palette.Length; i++) keys[i] = new GradientColorKey(Palette[i], (i + 0.5f) / Palette.Length);
        grad.SetKeys(keys, new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
        return new ParticleSystem.MinMaxGradient(grad) { mode = ParticleSystemGradientMode.RandomColor };
    }

    static GameObject SpawnConfetti(bool rain)
    {
        Vector3 center = TableCenter();
        var go = new GameObject("KonfetiSelebrasi");
        go.transform.position = center + Vector3.up * 9f;
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.duration = rain ? 3.4f : 0.4f;
        main.loop = false;
        main.playOnAwake = false;
        main.useUnscaledTime = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(2.2f, 3.4f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 3.5f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.30f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.gravityModifier = 0.9f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 700;
        main.startColor = ConfettiColors();

        var em = ps.emission;
        if (rain) em.rateOverTime = 160f;
        else { em.rateOverTime = 0f; em.SetBursts(new[] { new ParticleSystem.Burst(0f, 90) }); }

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(18f, 0.4f, 11f);

        var rot = ps.rotationOverLifetime;
        rot.enabled = true;
        rot.z = new ParticleSystem.MinMaxCurve(-4f, 4f);

        var fade = ps.colorOverLifetime;
        fade.enabled = true;
        var g2 = new Gradient();
        g2.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                   new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.75f), new GradientAlphaKey(0f, 1f) });
        fade.color = g2;

        var rend = go.GetComponent<ParticleSystemRenderer>();
        rend.material = new Material(Shader.Find("Sprites/Default"));
        ps.Play();
        return go;
    }

    // Dua meriam konfeti dari sisi kiri dan kanan papan, menembak ke atas dan ke tengah.
    void FireCannons()
    {
        Vector3 c = TableCenter();
        for (int side = -1; side <= 1; side += 2)
        {
            var go = new GameObject("MeriamKonfeti");
            go.transform.position = c + new Vector3(side * 11f, 0.5f, -2f);
            go.transform.rotation = Quaternion.LookRotation(new Vector3(-side * 0.55f, 1f, 0.1f).normalized);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.duration = 0.3f; main.loop = false; main.playOnAwake = false; main.useUnscaledTime = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(2.4f, 3.6f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(10f, 17f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.16f, 0.34f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.gravityModifier = 1.1f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 300;
            main.startColor = ConfettiColors();
            var em = ps.emission;
            em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, 110) });
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 22f; shape.radius = 0.4f;
            var rot = ps.rotationOverLifetime;
            rot.enabled = true; rot.z = new ParticleSystem.MinMaxCurve(-5f, 5f);
            var rend = go.GetComponent<ParticleSystemRenderer>();
            rend.material = new Material(Shader.Find("Sprites/Default"));
            ps.Play();
            _spawned.Add(go);
        }
    }

    // Satu ledakan kembang api di atas meja; posisi dan warna bergantian.
    void SpawnFirework(int index, Vector3 focus)
    {
        Vector3 c = TableCenter();
        Vector3[] spots = { new Vector3(-5f, 9f, 2f), new Vector3(5f, 10f, 1f), new Vector3(0f, 11.5f, 3f) };
        Color[][] colors =
        {
            new[] { new Color(1f, 0.82f, 0.25f), new Color(1f, 0.54f, 0.12f) },
            new[] { new Color(0.18f, 0.77f, 0.91f), new Color(1f, 0.96f, 0.90f) },
            new[] { new Color(1f, 0.35f, 0.54f), new Color(1f, 0.82f, 0.25f) }
        };
        var go = new GameObject("KembangApi");
        go.transform.position = c + spots[index % spots.Length];
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.duration = 0.3f; main.loop = false; main.playOnAwake = false; main.useUnscaledTime = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(1.1f, 1.7f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(5f, 8f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.22f, 0.4f);
        main.gravityModifier = 0.7f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 160;
        var cs = colors[index % colors.Length];
        main.startColor = new ParticleSystem.MinMaxGradient(cs[0], cs[1]);
        var em = ps.emission;
        em.rateOverTime = 0f;
        em.SetBursts(new[] { new ParticleSystem.Burst(0f, 130) });
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere; shape.radius = 0.2f;
        var fade = ps.colorOverLifetime;
        fade.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                  new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.6f), new GradientAlphaKey(0f, 1f) });
        fade.color = g;
        var size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0.2f)));
        var rend = go.GetComponent<ParticleSystemRenderer>();
        rend.material = new Material(Shader.Find("Sprites/Default"));
        ps.Play();
        _spawned.Add(go);
        Sfx.Play(SfxId.RoundTick, 1f, 1.4f + index * 0.15f);
    }
}
