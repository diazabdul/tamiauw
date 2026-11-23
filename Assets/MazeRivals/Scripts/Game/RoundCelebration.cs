using System;
using System.Collections;
using UnityEngine;

// Selebrasi sebelum layar peran / hasil match muncul.
//  - Ronde (singkat, ~1,6 s): gerak lambat sekilas, konfeti, banner "BALL/TABLE WINS THE ROUND!", kamera mendorong ke kucing pemenang.
//  - Akhir match (~3,6 s): gerak lambat lebih panjang, hujan konfeti, banner "WINNER!", dorongan kamera lebih dekat.
// Tombol konfirmasi melewati selebrasi. Tampilan banner dari prefab Resources/UI/RoundCelebration (kalau belum ada, hanya efek dunia).
public class RoundCelebration : MonoBehaviour
{
    public struct Info
    {
        public bool matchEnd;
        public bool winnerIsBallCat;   // kucing pemenang adalah kucing bola (bukan kucing meja)
        public string winnerName;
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
    GameObject _confetti;

    public bool Running => _routine != null;

    public void Run(Info info, Func<bool> skipPressed, Action<float> setTimeScale, Action onDone)
    {
        Cancel();
        _routine = StartCoroutine(Sequence(info, skipPressed, setTimeScale, onDone));
    }

    public void Cancel()
    {
        if (_routine != null) { StopCoroutine(_routine); _routine = null; }
        RestoreCamera();
        if (_confetti != null) Destroy(_confetti);
        _confetti = null;
        if (_ui != null) _ui.gameObject.SetActive(false);
    }

    void OnDisable() { Cancel(); }

    // ------------------------------------------------------------------
    IEnumerator Sequence(Info info, Func<bool> skipPressed, Action<float> setTimeScale, Action onDone)
    {
        float total = info.matchEnd ? 3.6f : 1.6f;
        float slowTime = info.matchEnd ? 0.9f : 0.5f;
        float slowScale = info.matchEnd ? 0.3f : 0.35f;
        float zoomK = info.matchEnd ? 0.20f : 0.12f;
        float zoomFov = info.matchEnd ? 1.35f : 1.18f;

        EnsureUi();
        SetupBanner(info);
        Vector3 focus = FindFocus(info);
        SaveCamera();
        _confetti = SpawnConfetti(info.matchEnd);

        float t = 0f;
        setTimeScale?.Invoke(slowScale);
        while (t < total)
        {
            t += Time.unscaledDeltaTime;
            if (t >= slowTime) setTimeScale?.Invoke(1f);

            float ease = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 0.55f)) * Mathf.Clamp01((total - t) / 0.3f);
            ApplyCamera(focus, ease, zoomK, zoomFov);
            AnimateBanner(t, total);

            if (t > 0.5f && skipPressed != null && skipPressed()) break;
            yield return null;
        }

        setTimeScale?.Invoke(1f);
        RestoreCamera();
        if (_confetti != null) Destroy(_confetti, 2f);   // sisa konfeti jatuh dulu
        _confetti = null;
        if (_ui != null) _ui.gameObject.SetActive(false);
        _routine = null;
        onDone?.Invoke();
    }

    // ------------------------------------------------------------------ kamera
    void SaveCamera()
    {
        _cam = Camera.main;
        if (_cam == null) return;
        _camPos = _cam.transform.position; _camRot = _cam.transform.rotation;
        _camFov = _cam.fieldOfView; _camOrtho = _cam.orthographicSize; _camSaved = true;
    }

    void ApplyCamera(Vector3 focus, float ease, float move, float zoom)
    {
        if (_cam == null || !_camSaved) return;
        Vector3 toFocus = focus - _camPos;
        _cam.transform.position = _camPos + toFocus * move * ease;
        if (toFocus.sqrMagnitude > 0.001f)
            _cam.transform.rotation = Quaternion.Slerp(_camRot, Quaternion.LookRotation(toFocus), 0.30f * ease);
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

    // Kucing pemenang kalau ketemu, kalau tidak tengah papan.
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

    // ------------------------------------------------------------------ banner
    void EnsureUi()
    {
        if (_ui != null) return;
        var prefab = Resources.Load<RoundCelebrationUI>("UI/RoundCelebration");
        if (prefab == null) return;
        _ui = Instantiate(prefab, transform);
        _ui.name = "CelebrationCanvas";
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
        if (_ui.Sub != null)
        {
            string name = string.IsNullOrWhiteSpace(info.winnerName) ? "" : info.winnerName.Trim();
            _ui.Sub.text = info.matchEnd && name.Length > 0 ? name + " wins the match!" : name;
            _ui.Sub.color = info.accent;
        }
    }

    void AnimateBanner(float t, float total)
    {
        if (_ui == null) return;
        float inK = Mathf.Clamp01((t - 0.1f) / 0.35f);
        float outK = Mathf.Clamp01((total - t) / 0.25f);
        _ui.Group.alpha = Mathf.Min(inK, outK);
        // membal masuk: 0.5 -> 1.12 -> 1
        float s = inK < 1f ? Mathf.LerpUnclamped(0.5f, 1f, EaseOutBack(inK)) : 1f;
        _ui.Banner.localScale = Vector3.one * s;
    }

    static float EaseOutBack(float k)
    {
        const float c1 = 1.70158f, c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(k - 1f, 3f) + c1 * Mathf.Pow(k - 1f, 2f);
    }

    // ------------------------------------------------------------------ konfeti
    static GameObject SpawnConfetti(bool rain)
    {
        Vector3 center = TableCenter();
        var go = new GameObject("KonfetiSelebrasi");
        go.transform.position = center + Vector3.up * 9f;
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.duration = rain ? 2.6f : 0.4f;
        main.loop = false;
        main.playOnAwake = false;
        main.useUnscaledTime = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(2.2f, 3.4f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 3.5f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.30f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.gravityModifier = 0.9f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 600;

        var grad = new Gradient { mode = GradientMode.Fixed };
        var keys = new GradientColorKey[Palette.Length];
        for (int i = 0; i < Palette.Length; i++) keys[i] = new GradientColorKey(Palette[i], (i + 0.5f) / Palette.Length);
        grad.SetKeys(keys, new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
        main.startColor = new ParticleSystem.MinMaxGradient(grad) { mode = ParticleSystemGradientMode.RandomColor };

        var em = ps.emission;
        if (rain)
        {
            em.rateOverTime = 150f;
        }
        else
        {
            em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, 90) });
        }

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
}
