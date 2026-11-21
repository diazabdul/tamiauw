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
        if (All.Count > 0 && All[0] == this) StoveSfx.PlayWarning();   // satu desis untuk semua kompor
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
                if (_phase == Phase.Warning) { _phase = Phase.Active; _timer = activeTime; if (All.Count > 0 && All[0] == this) StoveSfx.PlayIgnite(); }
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
        Material bodyMat = new Material(sh) { color = Cream };
        Material trimMat = new Material(sh) { color = new Color(0.78f, 0.86f, 0.80f) };   // mint
        Material topMat = new Material(sh) { color = new Color(0.30f, 0.29f, 0.34f) };
        Material grateMat = new Material(sh) { color = new Color(0.20f, 0.19f, 0.23f) };
        Material knobMat = new Material(sh) { color = new Color(0.97f, 0.80f, 0.45f) };

        float s0 = radius;
        // Badan kompor: kotak krem bersudut, pelat atas gelap, list mint di sisi
        MakePart(PrimitiveType.Cube, "Badan", new Vector3(0, 0.07f, 0), new Vector3(s0 * 1.9f, 0.14f, s0 * 1.9f), bodyMat);
        MakePart(PrimitiveType.Cube, "ListMint", new Vector3(0, 0.15f, 0), new Vector3(s0 * 1.96f, 0.035f, s0 * 1.96f), trimMat);
        MakePart(PrimitiveType.Cube, "PelatAtas", new Vector3(0, 0.175f, 0), new Vector3(s0 * 1.7f, 0.02f, s0 * 1.7f), topMat);

        // Mahkota tungku (bubut) + cincin yang berubah warna
        GameObject ringGo = MakeMesh("Cincin", StoveMeshes.Lathe(new[] {
            new Vector2(s0 * 0.34f, 0f), new Vector2(s0 * 0.64f, 0f), new Vector2(s0 * 0.62f, 0.07f), new Vector2(s0 * 0.5f, 0.11f), new Vector2(s0 * 0.38f, 0.07f) }, 28),
            new Vector3(0, 0.185f, 0), _ringMat);
        _ring = ringGo.GetComponent<Renderer>();
        MakeMesh("Tutup", StoveMeshes.Lathe(new[] {
            new Vector2(0f, 0.09f), new Vector2(s0 * 0.22f, 0.08f), new Vector2(s0 * 0.34f, 0.0f) }, 20), new Vector3(0, 0.185f, 0), grateMat);

        // Kisi besi: dua batang bersilang di atas tungku
        MakePart(PrimitiveType.Cube, "KisiA", new Vector3(0, 0.255f, 0), new Vector3(s0 * 1.5f, 0.04f, 0.09f), grateMat);
        MakePart(PrimitiveType.Cube, "KisiB", new Vector3(0, 0.255f, 0), new Vector3(0.09f, 0.04f, s0 * 1.5f), grateMat);
        // Kenop di sisi depan
        for (int i = -1; i <= 1; i += 2)
        {
            GameObject k = MakePart(PrimitiveType.Cylinder, "Kenop" + i, new Vector3(i * s0 * 0.42f, 0.15f, s0 * 0.98f), new Vector3(0.22f, 0.03f, 0.22f), knobMat);
            k.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        }

        _flameRoot = new GameObject("Api").transform;
        _flameRoot.SetParent(transform, false);
        const int n = 10;
        _flames = new Transform[n];
        _flameRenderers = new Renderer[n];
        Mesh flame = StoveMeshes.FlameMesh();
        for (int i = 0; i < n; i++)
        {
            float a = i / (float)n * Mathf.PI * 2f;
            Vector3 pos = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * radius * 0.5f;
            GameObject f = MakeMesh("Lidah" + i, flame, pos, _flameMat);
            f.transform.SetParent(_flameRoot, false);
            f.transform.localPosition = pos + new Vector3(0, 0.19f, 0);
            _flames[i] = f.transform;
            _flameRenderers[i] = f.GetComponent<Renderer>();
        }
    }

    GameObject MakeMesh(string name, Mesh mesh, Vector3 localPos, Material mat)
    {
        var g = new GameObject(name);
        g.transform.SetParent(transform, false);
        g.transform.localPosition = localPos;
        g.AddComponent<MeshFilter>().sharedMesh = mesh;
        var r = g.AddComponent<MeshRenderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        return g;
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

        float baseH = warn ? 0.35f : 1.2f;
        for (int i = 0; i < _flames.Length; i++)
        {
            float flick = 0.7f + 0.5f * Mathf.PerlinNoise(_seed + i * 1.7f, t * (warn ? 4f : 9f));
            float h = baseH * flick;
            float w = warn ? 0.5f : 0.7f;
            _flames[i].localScale = new Vector3(w, h, w);
            Vector3 p = _flames[i].localPosition;
            _flames[i].localPosition = new Vector3(p.x, 0.19f, p.z);
            _flames[i].localRotation = Quaternion.Euler(Mathf.Sin(t * 5f + i) * 6f, i * 36f, Mathf.Cos(t * 4f + i) * 6f);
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
