using System.Collections.Generic;
using MoreMountains.Feedbacks;
using MoreMountains.Tools;
using UnityEngine;

// Efek reaksi kucing: bubble di atas kepala + partikel (bunga, confetti, petasan) + squash.
// Gerak dan waktunya diatur Feel (MMF_Player, dibuat lewat kode saat Awake), partikelnya Particle System biasa.
// Dipasang di objek kucing (KucingMeja). Tidak bergantung pada TableCatPresenter selain event ronde yang sama.
public class CatFx : MonoBehaviour
{
    public enum Kind { Senang, Menang, Petasan, Panik, Oops, Waspada }

    [Tooltip("Model kucing (child) yang di-squash. Kosong = child pertama.")]
    public Transform model;
    public Vector3 bubbleOffset = new Vector3(4.2f, 6.0f, 0f);   // x = jarak ke arah tengah papan
    public float bubbleSize = 1.9f;
    public bool listenToEvents = true;
    [Tooltip("Kucing bola: reaksinya kebalikan dari kucing meja.")]
    public bool ballCat;

    struct Fx
    {
        public MMF_Player player;
        public string text;
        public Color textColor;
    }

    readonly Dictionary<Kind, Fx> _fx = new Dictionary<Kind, Fx>();
    Transform _bubble, _visual;
    TextMesh _text;
    Camera _cam;
    float _bobT;

    void Awake()
    {
        if (model == null && transform.childCount > 0) model = transform.GetChild(0);
        BuildBubble();
        BuildKinds();
    }

    void OnEnable()
    {
        if (!listenToEvents) return;
        CatStageEvents.RoundEnded += OnRoundEnded;
        CatStageEvents.BallFell += OnBallFell;
        TableEvents.WarningStarted += OnWarning;
        TableEvents.PunishmentStarted += OnPunishment;
    }

    void OnDisable()
    {
        CatStageEvents.RoundEnded -= OnRoundEnded;
        CatStageEvents.BallFell -= OnBallFell;
        TableEvents.WarningStarted -= OnWarning;
        TableEvents.PunishmentStarted -= OnPunishment;
    }

    void OnRoundEnded(bool tableWon) => Play((ballCat ? !tableWon : tableWon) ? Kind.Menang : Kind.Panik);
    void OnBallFell() => Play(ballCat ? Kind.Panik : Kind.Senang);
    void OnWarning() { if (!ballCat) Play(Kind.Waspada); }
    void OnPunishment(TablePunishment type, float duration) => Play(ballCat ? Kind.Senang : Kind.Panik);

    public void Play(Kind kind)
    {
        if (!_fx.TryGetValue(kind, out Fx fx) || fx.player == null)
        {
            Debug.LogWarning("CatFx: efek " + kind + " tidak terdaftar.");
            return;
        }
        Debug.Log("CatFx.Play " + kind + " (feedback: " + fx.player.FeedbacksList.Count + ", bubble scale " + _bubble.localScale + ")");
        _text.text = fx.text;
        _text.color = fx.textColor;
        fx.player.StopFeedbacks();
        fx.player.PlayFeedbacks();
    }

    void LateUpdate()
    {
        if (_bubble == null) return;
        if (_cam == null) _cam = Camera.main;
        _bobT += Time.deltaTime;
        // bubble digeser ke arah tengah papan supaya tidak keluar layar; ekornya menghadap kucing
        float side = transform.position.x >= 0f ? -1f : 1f;
        _bubble.position = transform.position + new Vector3(side * Mathf.Abs(bubbleOffset.x), bubbleOffset.y, bubbleOffset.z)
                           + Vector3.up * (Mathf.Sin(_bobT * 3f) * 0.12f);
        if (_cam != null) _bubble.rotation = _cam.transform.rotation;
        if (_visual != null)
        {
            // kamera memandang dari +Z ke -Z dengan kanan layar = -X; ekor sprite ada di kiri-bawah
            Vector3 sc = _visual.localScale;
            sc.x = Mathf.Abs(sc.x) * (side < 0f ? 1f : -1f);
            _visual.localScale = sc;
        }
    }

    // ---------------- bubble ----------------

    void BuildBubble()
    {
        var go = new GameObject("Bubble");
        go.transform.SetParent(transform, false);
        _bubble = go.transform;
        _bubble.localScale = Vector3.zero;

        Sprite sprite = MakeBubbleSprite();
        float s = bubbleSize / (sprite.rect.width / sprite.pixelsPerUnit);
        var visual = new GameObject("Isi");
        visual.transform.SetParent(go.transform, false);
        visual.transform.localScale = Vector3.one * s;
        _visual = visual.transform;
        var sr = visual.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = 100;

        var t = new GameObject("Teks");
        t.transform.SetParent(go.transform, false);
        t.transform.localPosition = new Vector3(0f, 0.74f * s, -0.02f);
        _text = t.AddComponent<TextMesh>();
        _text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        _text.fontSize = 64;
        _text.characterSize = bubbleSize * 0.02f;
        _text.anchor = TextAnchor.MiddleCenter;
        _text.alignment = TextAlignment.Center;
        _text.fontStyle = FontStyle.Bold;
        _text.color = new Color(0.17f, 0.12f, 0.25f);
        var mr = t.GetComponent<MeshRenderer>();
        mr.sharedMaterial = _text.font.material;
        mr.sortingOrder = 101;
    }

    static Sprite _bubbleSprite;
    static Sprite MakeBubbleSprite()
    {
        if (_bubbleSprite != null) return _bubbleSprite;
        const int W = 128, H = 112;
        var tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
        var px = new Color32[W * H];
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                float a = 0f; bool edge = false;
                // elips bubble di atas (y 28..111), ekor segitiga di bawah tengah
                float ex = (x - W * 0.5f) / (W * 0.5f - 2f), ey = (y - 70f) / 40f;
                float d = ex * ex + ey * ey;
                if (d <= 1f) { a = 1f; edge = d > 0.88f; }
                else
                {
                    if (y < 34 && y >= 2 && Mathf.Abs(x - (W * 0.5f - 14f)) < 16f * (1f - (34f - y) / 32f))
                    { a = 1f; edge = Mathf.Abs(x - (W * 0.5f - 14f)) > 16f * (1f - (34f - y) / 32f) - 3f; }
                }
                px[y * W + x] = a > 0f ? (edge ? new Color32(60, 40, 90, 255) : new Color32(255, 255, 255, 255)) : new Color32(0, 0, 0, 0);
            }
        tex.SetPixels32(px);
        tex.Apply();
        _bubbleSprite = Sprite.Create(tex, new Rect(0, 0, W, H), new Vector2(0.5f, 0.2f), 64f);
        return _bubbleSprite;
    }

    // ---------------- daftar efek ----------------

    void BuildKinds()
    {
        var petal = new[] { new Color(1f, 0.7f, 0.8f), new Color(1f, 0.85f, 0.9f), new Color(1f, 0.55f, 0.7f) };
        var confetti = new[] { new Color(1f, 0.35f, 0.4f), new Color(1f, 0.85f, 0.2f), new Color(0.3f, 0.8f, 0.5f), new Color(0.35f, 0.6f, 1f), new Color(0.8f, 0.45f, 1f) };
        var sweat = new[] { new Color(0.55f, 0.8f, 1f) };

        ParticleSystem pPetal = MakeBurst("Bunga", petal, 26, 2.2f, 0.12f, 1.4f, 0.55f, 40f, 0.9f);
        ParticleSystem pConfetti = MakeBurst("Confetti", confetti, 40, 4.5f, 0.2f, 1.1f, 1.2f, 55f, 1.6f);
        ParticleSystem pFire = MakeBurst("Petasan", confetti, 90, 9f, 0.28f, 0.55f, 1.6f, 180f, 2.2f);
        ParticleSystem pSweat = MakeBurst("Keringat", sweat, 6, 2.5f, 0.22f, 0.9f, 0.8f, 70f, 0f);

        Register(Kind.Senang, "hehe~", new Color(0.95f, 0.45f, 0.15f), pPetal, true, 1.25f, 1.4f);
        Register(Kind.Menang, "HAHA!", new Color(0.95f, 0.35f, 0.15f), pConfetti, true, 1.5f, 1.8f, pPetal);
        Register(Kind.Petasan, "YEAY!!", new Color(0.85f, 0.15f, 0.45f), pFire, true, 1.7f, 2.2f, pConfetti);
        Register(Kind.Panik, "!!", new Color(0.2f, 0.45f, 0.85f), pSweat, false, 1.3f, 1.5f);
        Register(Kind.Oops, "oops", new Color(0.4f, 0.3f, 0.55f), null, false, 1.1f, 1.3f);
        Register(Kind.Waspada, "!", new Color(0.95f, 0.55f, 0.1f), null, false, 1.0f, 1.0f);
    }

    void Register(Kind kind, string text, Color color, ParticleSystem ps, bool squashUp, float bubbleScale, float duration, ParticleSystem extra = null)
    {
        // dibuat nonaktif dulu supaya Awake MMF_Player sudah melihat daftar feedback-nya
        var go = new GameObject("Feel_" + kind);
        go.SetActive(false);
        go.transform.SetParent(transform, false);
        var player = go.AddComponent<MMF_Player>();
        player.InitializationMode = MMFeedbacks.InitializationModes.Script;   // init dilakukan otomatis saat Play pertama

        var pop = (MMF_Scale)player.AddFeedback(typeof(MMF_Scale));
        pop.AnimateScaleTarget = _bubble;
        pop.Mode = MMF_Scale.Modes.Absolute;
        pop.AnimateScaleDuration = duration;
        pop.UniformScaling = true;
        pop.RemapCurveZero = 0f;
        pop.RemapCurveOne = bubbleScale;
        pop.AnimateScaleTweenX = new MMTweenType(new AnimationCurve(
            new Keyframe(0f, 0f), new Keyframe(0.1f, 1.18f), new Keyframe(0.2f, 1f), new Keyframe(0.78f, 1f), new Keyframe(1f, 0f)), "AnimateX");

        if (model != null)
        {
            var sq = (MMF_SquashAndStretch)player.AddFeedback(typeof(MMF_SquashAndStretch));
            sq.SquashAndStretchTarget = model;
            sq.Mode = MMF_SquashAndStretch.Modes.Absolute;
            sq.Axis = MMF_SquashAndStretch.PossibleAxis.YtoXZ;
            sq.AnimateScaleDuration = 0.45f;
            sq.RemapCurveZero = 1f;
            sq.RemapCurveOne = squashUp ? 1.12f : 0.9f;
            sq.AnimateCurve = new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.25f, 1f), new Keyframe(0.6f, -0.35f), new Keyframe(1f, 0f));
        }

        foreach (ParticleSystem p in new[] { ps, extra })
        {
            if (p == null) continue;
            var f = (MMF_Particles)player.AddFeedback(typeof(MMF_Particles));
            f.BoundParticleSystem = p;
            f.Mode = MMF_Particles.Modes.Play;
        }

        go.SetActive(true);
        player.Initialization();
        _fx[kind] = new Fx { player = player, text = text, textColor = color };
    }

    // ---------------- partikel ----------------

    static Material _particleMat;

    ParticleSystem MakeBurst(string name, Color[] colors, int count, float speed, float size, float gravity, float life, float spread, float lift)
    {
        var go = new GameObject("Partikel_" + name);
        go.transform.SetParent(transform, false);
        go.transform.localPosition = new Vector3(0f, 4.2f, 0f);
        go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);   // sumbu partikel menunjuk ke atas

        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.playOnAwake = false;
        main.loop = false;
        main.duration = 0.5f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.7f, life);
        main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.5f, speed);
        main.startSize = new ParticleSystem.MinMaxCurve(size * 0.6f, size);
        main.gravityModifier = gravity;
        main.maxParticles = Mathf.Max(count + 10, 32);
        var start = new ParticleSystem.MinMaxGradient(colors[0], colors[colors.Length - 1]);
        start.mode = ParticleSystemGradientMode.TwoColors;
        main.startColor = start;
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);

        var em = ps.emission;
        em.rateOverTime = 0f;
        em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = spread * 0.5f;
        shape.radius = 0.3f;

        var rot = ps.rotationOverLifetime;
        rot.enabled = true;
        rot.z = new ParticleSystem.MinMaxCurve(-4f, 4f);

        var col = ps.colorOverLifetime;
        col.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                  new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) });
        col.color = g;

        var r = go.GetComponent<ParticleSystemRenderer>();
        if (_particleMat == null) _particleMat = new Material(Shader.Find("Sprites/Default"));
        r.sharedMaterial = _particleMat;
        r.sortingOrder = 90;
        return ps;
    }
}
