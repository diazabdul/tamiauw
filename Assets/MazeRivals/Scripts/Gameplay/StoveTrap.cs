using System.Collections.Generic;
using UnityEngine;

// Jebakan kompor (Level 3 dan 4). Semua kompor di level menyala bersamaan saat pemain meja menekan skill Trap:
//   Peringatan (api kecil berkedip merah) -> Aktif (api besar, bola yang menyentuh dianggap jatuh) -> padam.
// Posisi objek = pusat kompor di permukaan meja. Visual dibuat otomatis (gaya Mint & Krem), tidak perlu mesh.
public class StoveTrap : MonoBehaviour
{
    public enum Phase { Idle, Warning, Active }

    public static readonly List<StoveTrap> All = new List<StoveTrap>();

    public float radius = 1.0f;       // radius area panas
    public float warningTime = 1.0f;
    public float activeTime = 2.0f;

    public Phase CurrentPhase => _phase;
    public bool IsDeadly => _phase == Phase.Active;

    Phase _phase = Phase.Idle;
    float _timer;
    Transform _flameRoot;
    Transform[] _flames;
    Renderer[] _flameRenderers;
    Renderer _ring;
    Material _flameMat, _ringMat;
    float _seed;

    static readonly Color Cream = new Color(0.96f, 0.91f, 0.80f);
    static readonly Color Burner = new Color(0.36f, 0.34f, 0.40f);
    static readonly Color Warn = new Color(1.00f, 0.42f, 0.38f);
    static readonly Color FlameA = new Color(1.00f, 0.55f, 0.20f);
    static readonly Color FlameB = new Color(1.00f, 0.85f, 0.35f);

    void OnEnable() { if (!All.Contains(this)) All.Add(this); }
    void OnDisable() { All.Remove(this); }

    void Awake()
    {
        _seed = Random.value * 10f;
        BuildVisual();
        Apply(0f);
    }

    public void Activate()
    {
        if (_phase != Phase.Idle) return;
        _phase = Phase.Warning;
        _timer = warningTime;
    }

    public void ForceReset()
    {
        _phase = Phase.Idle;
        _timer = 0f;
        Apply(0f);
    }

    // Titik bidang meja (x, z lokal meja) apakah kena api. Radius dikecilkan sedikit supaya adil.
    public bool Hits(Vector2 planePoint, Vector2 center, float ballRadius)
    {
        if (_phase != Phase.Active) return false;
        float r = Mathf.Max(0.1f, radius * 0.85f);
        return (planePoint - center).sqrMagnitude < r * r;
    }

    void Update()
    {
        if (_phase != Phase.Idle)
        {
            _timer -= Time.deltaTime;
            if (_timer <= 0f)
            {
                if (_phase == Phase.Warning) { _phase = Phase.Active; _timer = activeTime; }
                else { _phase = Phase.Idle; _timer = 0f; }
            }
        }
        Apply(Time.time);
    }

    void BuildVisual()
    {
        Shader sh = Shader.Find("Sprites/Default");
        _flameMat = new Material(sh) { color = FlameA };
        _ringMat = new Material(sh) { color = Burner };
        Material baseMat = new Material(sh) { color = Cream };
        Material coreMat = new Material(sh) { color = Burner };

        // Pelat krem + cincin tungku
        MakePart(PrimitiveType.Cylinder, "Pelat", new Vector3(0, 0.02f, 0), new Vector3(radius * 2.0f, 0.02f, radius * 2.0f), baseMat);
        GameObject ringGo = MakePart(PrimitiveType.Cylinder, "Cincin", new Vector3(0, 0.035f, 0), new Vector3(radius * 1.55f, 0.02f, radius * 1.55f), _ringMat);
        _ring = ringGo.GetComponent<Renderer>();
        MakePart(PrimitiveType.Cylinder, "Inti", new Vector3(0, 0.05f, 0), new Vector3(radius * 0.9f, 0.02f, radius * 0.9f), coreMat);

        _flameRoot = new GameObject("Api").transform;
        _flameRoot.SetParent(transform, false);
        const int n = 8;
        _flames = new Transform[n];
        _flameRenderers = new Renderer[n];
        for (int i = 0; i < n; i++)
        {
            float a = i / (float)n * Mathf.PI * 2f;
            Vector3 pos = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * radius * 0.62f;
            GameObject f = MakePart(PrimitiveType.Sphere, "Lidah" + i, pos, Vector3.one * 0.3f, _flameMat);
            f.transform.SetParent(_flameRoot, false);
            f.transform.localPosition = pos;
            _flames[i] = f.transform;
            _flameRenderers[i] = f.GetComponent<Renderer>();
        }
    }

    GameObject MakePart(PrimitiveType type, string name, Vector3 localPos, Vector3 scale, Material mat)
    {
        GameObject g = GameObject.CreatePrimitive(type);
        g.name = name;
        Collider c = g.GetComponent<Collider>();
        if (c != null) Destroy(c);
        g.transform.SetParent(transform, false);
        g.transform.localPosition = localPos;
        g.transform.localScale = scale;
        Renderer r = g.GetComponent<Renderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        return g;
    }

    void Apply(float t)
    {
        if (_flames == null) return;
        bool warn = _phase == Phase.Warning;
        bool on = _phase == Phase.Active;

        // Cincin: krem-gelap saat diam, berkedip merah saat peringatan, merah-oranye saat aktif.
        Color ring = Burner;
        if (warn) ring = Color.Lerp(Burner, Warn, Mathf.PingPong(t * 6f, 1f));
        else if (on) ring = Color.Lerp(Warn, FlameA, 0.5f);
        _ringMat.color = ring;

        _flameRoot.gameObject.SetActive(warn || on);
        if (!(warn || on)) return;

        float baseH = warn ? 0.18f : 0.75f;
        for (int i = 0; i < _flames.Length; i++)
        {
            float flick = 0.7f + 0.5f * Mathf.PerlinNoise(_seed + i * 1.7f, t * (warn ? 4f : 9f));
            float h = baseH * flick;
            float w = warn ? 0.22f : 0.34f;
            _flames[i].localScale = new Vector3(w, h, w);
            Vector3 p = _flames[i].localPosition;
            _flames[i].localPosition = new Vector3(p.x, 0.05f + h * 0.5f, p.z);
            _flameRenderers[i].sharedMaterial = _flameMat;
        }
        _flameMat.color = warn ? Color.Lerp(Warn, FlameB, 0.3f) : Color.Lerp(FlameA, FlameB, Mathf.PingPong(t * 5f, 1f));
    }

    void OnDrawGizmos()
    {
        Gizmos.color = new Color(1f, 0.5f, 0.1f, 0.9f);
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.DrawWireSphere(Vector3.zero, radius);
    }
}
