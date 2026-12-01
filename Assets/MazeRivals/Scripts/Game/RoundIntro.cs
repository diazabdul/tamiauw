using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Intro tiap ronde: kartu peran selesai -> (ronde 1: kamera fly-in + banner level, efek dunia menyala)
// -> bola muncul dengan efek -> hitung mundur 3-2-1-GO -> kontrol dibuka. Semua dibuat lewat kode.
// Spasi/konfirmasi mempercepat fly-in dan banner, tapi hitung mundur dan efek bola tetap jalan.
public class RoundIntro : MonoBehaviour
{
    const float TourTime = 1.8f;      // kamera mengikuti kepala garis jalur
    const float PullTime = 0.8f;      // mundur ke frame normal
    const float FlyInTime = TourTime + PullTime;
    const float TourZoom = 1.7f;
    const float CountStep = 0.75f;

    static readonly Color Mint = new Color(0.55f, 0.82f, 0.70f);
    static readonly Color Cream = new Color(0.97f, 0.93f, 0.82f);
    static readonly Color Ink = new Color(0.20f, 0.17f, 0.24f);
    static readonly Color Gold = new Color(1f, 0.80f, 0.35f);

    Coroutine _routine;
    Camera _cam;
    Vector3 _camPos; Quaternion _camRot; float _camFov, _camOrtho; bool _camSaved;
    float _planeY; Vector3 _q0;
    GameObject _routeGo; LineRenderer _line; Material _lineMat; Transform _head; Gradient _gradient; List<Vector3> _routePoints;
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
        DestroyRouteLine();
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
            yield return FlyIn(level, round, totalRounds, skipPressed, ball);
        }
        else
        {
            SetBanner(null, round > totalRounds ? "DEUCE " + (round - totalRounds) : "ROUND " + round + " / " + totalRounds, 0f);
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
            yield return CountPop(nums[i], i == 2 ? Gold : Cream, 1.0f, CountStep);
        }

        // GO: kontrol dibuka di sini
        _ballRenderer = null;
        onGo?.Invoke();
        yield return CountPop("GO!", Gold, 1.35f, 0.55f);

        _count.gameObject.SetActive(false);
        _canvas.gameObject.SetActive(false);
        _routine = null;
    }

    // Tur singkat yang selalu berada di dalam frame akhir: mulai tertutup di titik awal, mengikuti kepala garis jalur
    // sampai finish, lalu mundur ke frame normal sementara seluruh jalur menyala.
    IEnumerator FlyIn(LevelData level, int round, int totalRounds, Func<bool> skipPressed, GameObject ball)
    {
        _cam = Camera.main;
        TableSurface surface = FindObjectOfType<TableSurface>();
        if (_cam != null)
        {
            _camPos = _cam.transform.position; _camRot = _cam.transform.rotation; _camFov = _cam.fieldOfView;
            _camOrtho = _cam.orthographicSize; _camSaved = true;
            _planeY = surface != null ? surface.PlaneToWorld(Vector2.zero, 0f).y : 0f;
            var plane = new Plane(Vector3.up, new Vector3(0f, _planeY, 0f));
            Ray center = _cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            _q0 = plane.Raycast(center, out float d0) ? center.GetPoint(d0) : _camPos + _camRot * Vector3.forward * 20f;
        }

        // Jalur otomatis
        List<Vector2> route = null;
        Vector3 startW = ball.transform.position;
        Vector3 goalW = startW;
        var finish = FindObjectOfType<FinishZone>();
        if (surface != null && finish != null)
        {
            var box = finish.GetComponent<BoxCollider>();
            goalW = box != null ? finish.transform.TransformPoint(box.center) : finish.transform.position;
            float r = 0.5f;
            var sc = ball.GetComponent<SphereCollider>();
            if (sc != null) r = sc.radius * Mathf.Max(ball.transform.lossyScale.x, Mathf.Max(ball.transform.lossyScale.y, ball.transform.lossyScale.z));
            try { route = IntroRoute.Compute(surface, surface.WorldToPlane(startW), surface.WorldToPlane(goalW), r); }
            catch (Exception e) { Debug.LogWarning("Rute intro gagal dihitung: " + e.Message); }
        }
        float routeLen = 0f;
        var world = new List<Vector3>();
        if (route != null && route.Count > 1 && surface != null)
        {
            for (int i = 0; i < route.Count; i++) world.Add(surface.PlaneToWorld(route[i], 0.07f));
            for (int i = 1; i < world.Count; i++) routeLen += (world[i] - world[i - 1]).magnitude;
        }
        BuildRouteLine(world);

        // Efek dunia pamer
        Sparkles();
        for (int i = 0; i < StoveTrap.All.Count; i++) StoveTrap.All[i].Activate();
        StoveSfx.PlayFlyby();

        string d = LevelDisplay.Difficulty(level);
        string diff = d.Length > 0 ? d + "  |  " : "";
        string skill = LevelDisplay.SkillLabel(level);
        SetBanner(level != null ? level.levelName.ToUpperInvariant() : "LEVEL", diff + skill, 0f);

        float t = 0f;
        bool skipped = false;
        Vector3 focus = world.Count > 0 ? world[0] : startW;
        while (t < FlyInTime && !skipped)
        {
            t += Time.deltaTime;
            Vector3 head;
            float zoom, headFrac;
            if (t < TourTime)
            {
                float k = Mathf.Clamp01(t / TourTime);
                headFrac = k * k * (3f - 2f * k);
                head = world.Count > 1 ? PointAt(world, routeLen * headFrac) : startW;
                float zin = Mathf.Clamp01(t / 0.35f);
                zoom = Mathf.Lerp(1f, TourZoom, zin * zin * (3f - 2f * zin));   // dorong masuk halus di awal
            }
            else
            {
                float k = Mathf.Clamp01((t - TourTime) / (FlyInTime - TourTime));
                float e = k * k * (3f - 2f * k);
                headFrac = 1f;
                Vector3 end = world.Count > 1 ? world[world.Count - 1] : goalW;
                head = Vector3.Lerp(end, _q0, e);
                zoom = Mathf.Lerp(TourZoom, 1f, e);
            }
            focus = Vector3.Lerp(focus, head, 1f - Mathf.Exp(-9f * Time.deltaTime));
            SetView(focus, zoom);
            UpdateRouteLine(headFrac, t, Mathf.Clamp01((FlyInTime - t) / 0.35f));
            ApplyBanner(t);
            if (skipPressed != null && skipPressed()) skipped = true;
            yield return null;
        }
        RestoreCamera();
        DestroyRouteLine();

        float o = 0f;
        while (o < 0.25f)
        {
            o += Time.deltaTime;
            _bannerGroup.alpha = Mathf.Min(_bannerGroup.alpha, 1f - o / 0.25f);
            yield return null;
        }
        _bannerGroup.alpha = 0f;
    }

    static Vector3 PointAt(List<Vector3> pts, float dist)
    {
        for (int i = 1; i < pts.Count; i++)
        {
            float seg = (pts[i] - pts[i - 1]).magnitude;
            if (dist <= seg || i == pts.Count - 1) return Vector3.Lerp(pts[i - 1], pts[i], seg > 0.0001f ? Mathf.Clamp01(dist / seg) : 1f);
            dist -= seg;
        }
        return pts[pts.Count - 1];
    }

    // Arahkan pusat bidikan ke titik dunia dengan zoom z, dibatasi supaya tepi bidikan tidak pernah keluar dari frame akhir.
    void SetView(Vector3 target, float zoom)
    {
        if (_cam == null || !_camSaved) return;
        float z = Mathf.Max(1f, zoom);
        _cam.transform.SetPositionAndRotation(_camPos, _camRot);
        _cam.fieldOfView = _camFov;
        _cam.orthographicSize = _camOrtho;

        float lim = (1f - 1f / z) * 0.92f;
        Vector3 vp = _cam.WorldToViewportPoint(target);
        float nx = Mathf.Clamp(vp.x * 2f - 1f, -lim, lim);
        float ny = Mathf.Clamp(vp.y * 2f - 1f, -lim, lim);
        Ray ray = _cam.ViewportPointToRay(new Vector3((nx + 1f) * 0.5f, (ny + 1f) * 0.5f, 0f));
        var plane = new Plane(Vector3.up, new Vector3(0f, _planeY, 0f));
        if (plane.Raycast(ray, out float d))
            _cam.transform.position = _camPos + (ray.GetPoint(d) - _q0);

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
        DestroyRouteLine();
    }

    // ------------------------------------------------------------------ garis jalur
    void BuildRouteLine(List<Vector3> pts)
    {
        DestroyRouteLine();
        if (pts == null || pts.Count < 2) return;
        _routeGo = new GameObject("JalurSorot");
        _routeGo.transform.rotation = Quaternion.Euler(-90f, 0f, 0f);   // garis rata menghadap atas
        _line = _routeGo.AddComponent<LineRenderer>();
        _line.useWorldSpace = true;
        _line.alignment = LineAlignment.TransformZ;
        _line.textureMode = LineTextureMode.Tile;
        _line.numCornerVertices = 6;
        _line.numCapVertices = 6;
        _line.widthMultiplier = 0.34f;
        _line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        _line.receiveShadows = false;
        _line.positionCount = pts.Count;
        _line.SetPositions(pts.ToArray());
        _lineMat = new Material(Shader.Find("Sprites/Default")) { mainTexture = DashTexture() };
        _lineMat.mainTextureScale = new Vector2(1f / 0.7f, 1f);
        _line.sharedMaterial = _lineMat;

        var head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Destroy(head.GetComponent<Collider>());
        head.transform.SetParent(_routeGo.transform, true);
        head.transform.localScale = Vector3.one * 0.55f;
        head.GetComponent<Renderer>().sharedMaterial = new Material(Shader.Find("Sprites/Default")) { color = Gold };
        head.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        _head = head.transform;
        _gradient = new Gradient();
        _routePoints = pts;
    }

    static Texture2D _dash;
    static Texture2D DashTexture()
    {
        if (_dash != null) return _dash;
        const int w = 32, h = 8;
        var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear };
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                // kapsul pendek di separuh pertama, kosong di separuh sisanya
                float u = (x + 0.5f) / (w * 0.55f);
                bool on = u <= 1f;
                float vy = (y + 0.5f) / h * 2f - 1f;
                float edge = on ? Mathf.Clamp01((1f - Mathf.Abs(vy)) * 3f) * Mathf.Clamp01(Mathf.Min(u, 1f - u) * 6f) : 0f;
                t.SetPixel(x, y, new Color(1f, 1f, 1f, edge));
            }
        t.Apply();
        _dash = t;
        return t;
    }

    void UpdateRouteLine(float headFrac, float time, float fade)
    {
        if (_line == null) return;
        float h = Mathf.Clamp(headFrac, 0.001f, 1f);
        float a = (0.55f + 0.35f * Mathf.Sin(time * 8f)) * fade;
        var colors = new[] { new GradientColorKey(Mint, 0f), new GradientColorKey(Gold, 1f) };
        var alphas = headFrac >= 0.999f
            ? new[] { new GradientAlphaKey(a, 0f), new GradientAlphaKey(a, 1f) }
            : new[] { new GradientAlphaKey(a, 0f), new GradientAlphaKey(a, h), new GradientAlphaKey(0f, Mathf.Min(1f, h + 0.002f)), new GradientAlphaKey(0f, 1f) };
        _gradient.SetKeys(colors, alphas);
        _line.colorGradient = _gradient;
        _lineMat.mainTextureOffset = new Vector2(-time * 1.6f, 0f);

        if (_head != null && _routePoints != null)
        {
            float len = 0f;
            for (int i = 1; i < _routePoints.Count; i++) len += (_routePoints[i] - _routePoints[i - 1]).magnitude;
            _head.position = PointAt(_routePoints, len * h) + Vector3.up * 0.05f;
            float s = 0.5f + 0.12f * Mathf.Sin(time * 14f);
            _head.localScale = Vector3.one * s * (headFrac >= 0.999f ? fade : 1f);
        }
    }

    void DestroyRouteLine()
    {
        if (_routeGo != null) Destroy(_routeGo);
        _routeGo = null; _line = null; _head = null; _routePoints = null;
    }

    void Sparkles()
    {
        Vector3 center = Vector3.zero;
        var surface = FindObjectOfType<TableSurface>();
        if (surface != null) center = surface.transform.TransformPoint(new Vector3(0f, surface.surfaceHeight + 0.5f, 0f));
        var go = new GameObject("DebuPamer");
        go.transform.position = center;
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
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

        // Tampilan dari prefab (Resources/UI/RoundIntro) supaya font dan gaya bisa diedit di Unity. Kalau belum dibuat, dibangun lewat kode.
        var prefab = Resources.Load<RoundIntroUI>("UI/RoundIntro");
        if (prefab != null)
        {
            var inst = Instantiate(prefab, transform);
            inst.name = "IntroCanvas";
            _canvas = inst.GetComponent<Canvas>();
            _count = inst.Count;
            _bannerRt = inst.Banner;
            _bannerGroup = inst.BannerGroup;
            _title = inst.Title;
            _sub = inst.Sub;
            return;
        }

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
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;   // 1920x1080 selalu muat penuh (16:10, 21:9, dll tidak terpotong)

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
