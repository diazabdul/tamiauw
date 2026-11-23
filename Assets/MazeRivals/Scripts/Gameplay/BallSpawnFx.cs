using UnityEngine;

// Efek kemunculan bola: percikan menyatu ke titik awal, cincin kejut, dan bola "meletup" (membesar lalu menciut).
// Dipakai saat intro ronde dan saat bola respawn. Visual saja.
public static class BallSpawnFx
{
    public static void Play(GameObject ball, bool revealRenderer)
    {
        if (ball == null) return;
        var r = ball.GetComponent<Renderer>();
        if (revealRenderer && r != null) r.enabled = true;

        Color c = Color.white;
        if (r != null)
        {
            var mpb = new MaterialPropertyBlock();
            r.GetPropertyBlock(mpb);
            c = mpb.isEmpty ? r.sharedMaterial.color : mpb.GetColor("_Color");
        }
        Vector3 p = ball.transform.position;

        Converge(p, c);
        Ring(p, Color.Lerp(c, Color.white, 0.4f), 0.55f, 4.2f);
        Ring(p, new Color(0.55f, 0.82f, 0.70f), 0.8f, 6f);

        var pop = ball.GetComponent<PopScale>();
        if (pop == null) pop = ball.AddComponent<PopScale>();
        pop.Begin();
        Sfx.Play(SfxId.BallRespawn);
    }

    static void Converge(Vector3 pos, Color c)
    {
        var go = new GameObject("PercikanMuncul");
        go.transform.position = pos;
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.duration = 0.6f;
        main.loop = false;
        main.playOnAwake = false;
        main.startLifetime = 0.55f;
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.28f);
        main.startColor = new ParticleSystem.MinMaxGradient(c, new Color(0.97f, 0.93f, 0.82f));
        main.maxParticles = 60;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var em = ps.emission;
        em.rateOverTime = 0f;
        em.SetBursts(new[] { new ParticleSystem.Burst(0f, 60) });
        var sh = ps.shape;
        sh.shapeType = ParticleSystemShapeType.Circle;
        sh.radius = 1.7f;
        sh.rotation = new Vector3(90f, 0f, 0f);   // lingkaran mendatar
        var vel = ps.velocityOverLifetime;
        vel.enabled = true;
        vel.space = ParticleSystemSimulationSpace.Local;
        vel.radial = new ParticleSystem.MinMaxCurve(-3.1f);   // menyatu ke pusat
        var col = ps.colorOverLifetime;
        col.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                  new[] { new GradientAlphaKey(0.2f, 0f), new GradientAlphaKey(1f, 0.6f), new GradientAlphaKey(0f, 1f) });
        col.color = g;
        var rend = go.GetComponent<ParticleSystemRenderer>();
        rend.material = new Material(Shader.Find("Sprites/Default"));
        ps.Play();
        Object.Destroy(go, 1.5f);
    }

    static void Ring(Vector3 pos, Color c, float life, float maxSize)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        Object.Destroy(go.GetComponent<Collider>());
        go.name = "CincinMuncul";
        go.transform.position = pos + Vector3.down * 0.3f;
        var rend = go.GetComponent<Renderer>();
        rend.sharedMaterial = new Material(Shader.Find("Sprites/Default")) { color = new Color(c.r, c.g, c.b, 0.7f) };
        rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        var f = go.AddComponent<RingFade>();
        f.life = life; f.maxSize = maxSize; f.baseColor = c;
    }

    class RingFade : MonoBehaviour
    {
        public float life, maxSize;
        public Color baseColor;
        float _t;
        Renderer _r;
        void Awake() { _r = GetComponent<Renderer>(); }
        void Update()
        {
            _t += Time.deltaTime;
            float k = Mathf.Clamp01(_t / life);
            float s = Mathf.Lerp(0.4f, maxSize, 1f - (1f - k) * (1f - k));
            transform.localScale = new Vector3(s, 0.015f, s);
            if (_r != null) _r.sharedMaterial.color = new Color(baseColor.r, baseColor.g, baseColor.b, 0.7f * (1f - k));
            if (k >= 1f) Destroy(gameObject);
        }
    }

    // Bola membesar melebihi ukuran, menciut sedikit, lalu mantap di ukuran asli.
    class PopScale : MonoBehaviour
    {
        Vector3 _base;
        bool _has;
        float _t;
        const float Life = 0.55f;

        public void Begin()
        {
            if (!_has) { _base = transform.localScale; _has = true; }
            else transform.localScale = _base;
            _t = 0f;
            enabled = true;
            Apply(0f);
        }

        void Apply(float k)
        {
            // 0 -> 1.35 -> 0.92 -> 1
            float s;
            if (k < 0.45f) s = Mathf.Lerp(0f, 1.35f, 1f - Mathf.Pow(1f - k / 0.45f, 2f));
            else if (k < 0.75f) s = Mathf.Lerp(1.35f, 0.92f, (k - 0.45f) / 0.3f);
            else s = Mathf.Lerp(0.92f, 1f, (k - 0.75f) / 0.25f);
            transform.localScale = _base * s;
        }

        void Update()
        {
            _t += Time.deltaTime;
            float k = Mathf.Clamp01(_t / Life);
            Apply(k);
            if (k >= 1f) { transform.localScale = _base; enabled = false; }
        }

        void OnDisable()
        {
            if (_has && _t < Life) transform.localScale = _base;
        }
    }
}
