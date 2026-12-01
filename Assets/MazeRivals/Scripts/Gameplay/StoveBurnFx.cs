using MoreMountains.Feedbacks;
using MoreMountains.Tools;
using UnityEngine;
using UnityEngine.Events;

// Efek bola terbakar saat kena kompor: bola menghitam, api membungkus bola, letupan bunga api,
// asap hitam, bola terlempar ke atas sambil berputar. Dipasang otomatis oleh BallController.
public class StoveBurnFx : MonoBehaviour
{
    const float Duration = 2.2f;
    const float ExplodeAt = 0.8f;   // detik setelah mulai terbakar

    Renderer _r;
    MaterialPropertyBlock _mpb;
    Color _orig = Color.white;
    bool _hadOrig;
    float _t;
    Transform[] _flames;
    Material _flameMat;
    float _radius = 0.5f;
    float _seed;
    bool _exploded;
    bool _rendererWasOn = true;
    MMF_Player _feel;

    public static void Play(GameObject ball, float radius)
    {
        var fx = ball.GetComponent<StoveBurnFx>();
        if (fx == null) fx = ball.AddComponent<StoveBurnFx>();
        fx.Begin(radius);
    }

    void Begin(float radius)
    {
        _radius = radius;
        _seed = Random.value * 10f;
        _t = 0f;
        _exploded = false;
        _r = GetComponent<Renderer>();
        if (_r != null) _rendererWasOn = _r.enabled;
        _mpb = new MaterialPropertyBlock();
        if (_r != null)
        {
            _r.GetPropertyBlock(_mpb);
            if (!_hadOrig)
            {
                _orig = _mpb.isEmpty ? _r.sharedMaterial.color : _mpb.GetColor("_Color");
                _hadOrig = true;
            }
        }
        if (_flames == null) BuildFlames();
        foreach (var f in _flames) f.gameObject.SetActive(true);

        Vector3 p = transform.position;
        Burst(p, 45, new Color(1f, 0.55f, 0.15f), new Color(1f, 0.9f, 0.4f), 0.35f, 0.9f, 3.5f, 0.2f, -0.2f, 0.28f);   // api
        Burst(p, 25, new Color(1f, 0.95f, 0.5f), new Color(1f, 0.6f, 0.2f), 0.12f, 0.6f, 6.5f, 0.1f, 1.2f, 0.12f);     // bunga api
        Burst(p, 20, new Color(0.15f, 0.14f, 0.17f, 0.85f), new Color(0.35f, 0.34f, 0.38f, 0f), 0.9f, 1.8f, 1.2f, 0.5f, -0.35f, 0.5f); // asap
        StoveSfx.PlayBurn();
        enabled = true;
        PlayFeel();
    }

    void BuildFlames()
    {
        _flameMat = new Material(Shader.Find("Sprites/Default")) { color = new Color(1f, 0.6f, 0.2f) };
        Mesh mesh = StoveMeshes.FlameMesh();
        _flames = new Transform[6];
        for (int i = 0; i < _flames.Length; i++)
        {
            var g = new GameObject("ApiBola" + i);
            g.transform.SetParent(transform, false);
            g.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = g.AddComponent<MeshRenderer>();
            r.sharedMaterial = _flameMat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            _flames[i] = g.transform;
        }
    }

    void Update()
    {
        _t += Time.deltaTime;
        float k = Mathf.Clamp01(_t / Duration);
        if (!_exploded && _t >= ExplodeAt + 0.3f) Explode();   // cadangan kalau event Feel tidak terpanggil

        // Bola menghitam cepat; setelah meledak bola tersembunyi lalu pulih di akhir
        if (_r != null && _hadOrig)
        {
            float burn = k < 0.8f ? Mathf.Clamp01(_t / 0.35f) : 1f - (k - 0.8f) / 0.2f;
            Color c = Color.Lerp(_orig, new Color(0.08f, 0.07f, 0.08f), burn);
            _r.GetPropertyBlock(_mpb);
            _mpb.SetColor("_Color", c);
            _r.SetPropertyBlock(_mpb);
        }

        // Api mengelilingi bola (ukuran dunia, dikompensasi skala bola)
        Vector3 ls = transform.lossyScale;
        float inv = 1f / Mathf.Max(0.0001f, Mathf.Max(ls.x, Mathf.Max(ls.y, ls.z)));
        float fade = _exploded ? 0f : 1f;
        for (int i = 0; i < _flames.Length; i++)
        {
            float a = i / (float)_flames.Length * Mathf.PI * 2f + _t * 3f;
            float flick = 0.7f + 0.6f * Mathf.PerlinNoise(_seed + i * 1.3f, _t * 10f);
            float h = _radius * 2.2f * flick * fade;
            float w = _radius * 1.1f * fade;
            _flames[i].localPosition = new Vector3(Mathf.Cos(a) * _radius * 0.7f, -_radius * 0.3f, Mathf.Sin(a) * _radius * 0.7f) * inv;
            _flames[i].rotation = Quaternion.Euler(0f, a * Mathf.Rad2Deg, 0f);
            _flames[i].localScale = new Vector3(w, h, w) * inv;
        }
        _flameMat.color = Color.Lerp(new Color(1f, 0.45f, 0.15f), new Color(1f, 0.9f, 0.4f), Mathf.PingPong(_t * 6f, 1f));

        if (_t >= Duration) Stop();
    }

    void Stop()
    {
        if (_r != null) _r.enabled = _rendererWasOn;
        if (_r != null && _hadOrig)
        {
            _r.GetPropertyBlock(_mpb);
            _mpb.SetColor("_Color", _orig);
            _r.SetPropertyBlock(_mpb);
        }
        if (_flames != null) foreach (var f in _flames) if (f != null) f.gameObject.SetActive(false);
        enabled = false;
    }

    void OnDisable()
    {
        if (_r != null && _exploded) _r.enabled = _rendererWasOn;
        if (_t > 0f && _t < Duration) Stop();
    }

    // Urutan Feel: getar kecil saat terbakar -> jeda -> event ledakan -> getar besar.
    void PlayFeel()
    {
        Camera cam = Camera.main;
        if (cam != null && cam.GetComponent<MMCameraShaker>() == null)
        {
            cam.gameObject.AddComponent<MMCameraShaker>();   // MMWiggle ikut terpasang otomatis
            // MMWiggle baru membuat PositionWiggleProperties di Start(). Getaran pertama dipicu sebelum itu
            // dan di build properti-nya masih null (NullReferenceException), jadi inisialisasi sekarang.
            MMWiggle wiggle = cam.GetComponent<MMWiggle>();
            if (wiggle != null) wiggle.Initialization();
        }

        try
        {
            if (_feel == null)
            {
                var go = new GameObject("FeelTerbakar");
                go.transform.SetParent(transform, false);
                _feel = go.AddComponent<MMF_Player>();
                _feel.AutoPlayOnStart = false;
                _feel.AutoPlayOnEnable = false;

                var rumble = (MMF_CameraShake)_feel.AddFeedback(typeof(MMF_CameraShake));
                rumble.CameraShakeProperties = new MMCameraShakeProperties(ExplodeAt, 0.12f, 30f);

                var wait = (MMF_Pause)_feel.AddFeedback(typeof(MMF_Pause));
                wait.PauseDuration = ExplodeAt;

                var boom = (MMF_Events)_feel.AddFeedback(typeof(MMF_Events));
                boom.PlayEvents = new UnityEvent();
                boom.PlayEvents.AddListener(Explode);

                var big = (MMF_CameraShake)_feel.AddFeedback(typeof(MMF_CameraShake));
                big.CameraShakeProperties = new MMCameraShakeProperties(0.65f, 0.75f, 38f);

                _feel.Initialization();
            }
            _feel.PlayFeedbacks();
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("Feel gagal dijalankan, memakai pewaktu cadangan: " + e.Message);
        }
    }

    // Ledakan: bola lenyap, bola api besar, gelombang kejut, bunga api, asap tebal, kilatan cahaya.
    void Explode()
    {
        if (_exploded) return;
        _exploded = true;
        if (_r != null) _r.enabled = false;
        if (_flames != null) foreach (var f in _flames) f.gameObject.SetActive(false);

        Vector3 p = transform.position;
        Burst(p, 90, new Color(1f, 0.5f, 0.12f), new Color(1f, 0.9f, 0.4f), 0.9f, 0.9f, 5.5f, 0.3f, -0.1f, 0.7f);        // bola api
        Burst(p, 50, new Color(1f, 0.95f, 0.6f), new Color(1f, 0.55f, 0.2f), 0.15f, 1.0f, 11f, 0.2f, 1.6f, 0.15f);      // bunga api
        Burst(p, 35, new Color(0.12f, 0.11f, 0.13f, 0.9f), new Color(0.4f, 0.38f, 0.42f, 0f), 1.4f, 2.0f, 2.2f, 0.6f, -0.3f, 0.8f); // asap
        Shockwave(p);
        Flash(p);
        StoveSfx.PlayExplosion();
    }

    static void Shockwave(Vector3 pos)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        Object.Destroy(go.GetComponent<Collider>());
        go.name = "Gelombang";
        go.transform.position = pos;
        var rend = go.GetComponent<Renderer>();
        rend.sharedMaterial = new Material(Shader.Find("Sprites/Default")) { color = new Color(1f, 0.85f, 0.5f, 0.8f) };
        rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        go.AddComponent<ExpandFade>();
    }

    static void Flash(Vector3 pos)
    {
        var go = new GameObject("KilatLedakan");
        go.transform.position = pos + Vector3.up * 1.2f;
        var l = go.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = new Color(1f, 0.7f, 0.3f);
        l.range = 9f;
        l.intensity = 6f;
        go.AddComponent<ExpandFade>().flashLight = l;
    }

    // Membesar sambil memudar, lalu hancur sendiri (gelombang kejut dan kilatan).
    class ExpandFade : MonoBehaviour
    {
        public Light flashLight;
        float _t;
        Renderer _rend;
        const float Life = 0.45f;
        void Awake() { _rend = GetComponent<Renderer>(); }
        void Update()
        {
            _t += Time.deltaTime;
            float k = Mathf.Clamp01(_t / Life);
            if (_rend != null)
            {
                float s = Mathf.Lerp(0.6f, 7f, 1f - (1f - k) * (1f - k));
                transform.localScale = new Vector3(s, 0.02f, s);
                Color c = _rend.sharedMaterial.color; c.a = 0.8f * (1f - k); _rend.sharedMaterial.color = c;
            }
            if (flashLight != null) flashLight.intensity = 6f * (1f - k);
            if (k >= 1f) Destroy(gameObject);
        }
    }

    static void Burst(Vector3 pos, int count, Color from, Color to, float size, float life, float speed, float radius, float gravity, float sizeVar)
    {
        var go = new GameObject("BurnBurst");
        go.transform.position = pos;
        var ps = go.AddComponent<ParticleSystem>();
        // ParticleSystem baru sudah Play (playOnAwake bawaan). Hentikan dulu, karena duration tidak boleh diubah saat sedang berjalan.
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.duration = 0.4f;
        main.loop = false;
        main.playOnAwake = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.6f, life);
        main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.4f, speed);
        main.startSize = new ParticleSystem.MinMaxCurve(size * 0.6f, size + sizeVar);
        main.startColor = new ParticleSystem.MinMaxGradient(from, to);
        main.gravityModifier = gravity;
        main.maxParticles = count;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var emission = ps.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, count) });
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = radius;
        var vel = ps.velocityOverLifetime;
        vel.enabled = true;
        vel.space = ParticleSystemSimulationSpace.World;
        // Ketiga sumbu harus memakai mode kurva yang sama (di build tidak ditoleransi dan error tiap frame).
        vel.x = new ParticleSystem.MinMaxCurve(0f, 0f);
        vel.y = new ParticleSystem.MinMaxCurve(1.5f, 3.5f);
        vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);
        var sol = ps.sizeOverLifetime;
        sol.enabled = true;
        sol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0, 0.6f), new Keyframe(0.3f, 1f), new Keyframe(1, 0f)));
        var col = ps.colorOverLifetime;
        col.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                  new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.8f, 0.6f), new GradientAlphaKey(0f, 1f) });
        col.color = g;
        var rend = go.GetComponent<ParticleSystemRenderer>();
        rend.material = new Material(Shader.Find("Sprites/Default"));
        ps.Play();
        Object.Destroy(go, life + 1f);
    }
}
