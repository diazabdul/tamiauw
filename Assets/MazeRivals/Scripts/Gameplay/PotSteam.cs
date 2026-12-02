using UnityEngine;

/// <summary>
/// Uap looping di atas panci. Lebih deras saat papan diperingatkan / kena hukuman (panik).
/// Dipasang pada objek panci; partikel dibuat otomatis.
/// </summary>
public class PotSteam : MonoBehaviour
{
    public Vector3 localOffset = new Vector3(0f, 2.4f, 0f);
    public float normalRate = 4f;
    public float panicRate = 12f;
    public float panicDuration = 2.5f;

    ParticleSystem ps;
    float panicUntil;
    static Material mat;
    static Texture2D puff;

    void OnEnable()
    {
        TableEvents.WarningStarted += OnWarning;
        TableEvents.PunishmentStarted += OnPunish;
    }

    void OnDisable()
    {
        TableEvents.WarningStarted -= OnWarning;
        TableEvents.PunishmentStarted -= OnPunish;
    }

    void OnWarning() => panicUntil = Time.time + panicDuration;
    void OnPunish(TablePunishment t, float d) => panicUntil = Time.time + Mathf.Max(d, panicDuration);

    void Start()
    {
        var go = new GameObject("UapPanci");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = localOffset;
        go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
        ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.loop = true;
        main.playOnAwake = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 2.0f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 2.4f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.8f, 1.3f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startColor = new Color(0.78f, 0.84f, 0.93f, 0.7f);
        main.maxParticles = 80;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var em = ps.emission; em.rateOverTime = normalRate;
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 12f; sh.radius = 0.35f;
        var sz = ps.sizeOverLifetime; sz.enabled = true;
        sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.5f, 1f, 1.8f));
        var col = ps.colorOverLifetime; col.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                  new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(0f, 1f) });
        col.color = g;
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = GetMat();
        r.sortingOrder = 80;
        ps.Play();
    }

    void Update()
    {
        if (ps == null) return;
        var em = ps.emission;
        em.rateOverTime = Time.time < panicUntil ? panicRate : normalRate;
    }

    static Material GetMat()
    {
        if (mat != null) return mat;
        const int N = 64;
        puff = new Texture2D(N, N, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(N / 2f, N / 2f)) / (N / 2f);
                float a = Mathf.Clamp01(1f - d); a = a * a * (3f - 2f * a);
                puff.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        puff.Apply();
        mat = new Material(Shader.Find("Sprites/Default")) { mainTexture = puff };
        return mat;
    }
}
