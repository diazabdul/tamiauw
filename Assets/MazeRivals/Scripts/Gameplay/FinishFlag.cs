using UnityEngine;

// Penanda finish: sorotan emas lembut di sekitar keset dan ikan yang melayang berputar di atasnya.
// Dipasang otomatis oleh RoundManager pada FinishZone yang belum punya penanda. Visual saja, tidak memengaruhi gameplay.
public class FinishFlag : MonoBehaviour
{
    GameObject _root;
    Transform _fish;
    Vector3 _fishBase;

    static Texture2D _glow;
    static readonly Color Gold = new Color(1f, 0.82f, 0.25f);
    Material _glowMat;

    // Cahaya lembut berbentuk bulat untuk sorotan di sekitar pad finish.
    static Texture2D Glow()
    {
        if (_glow != null) return _glow;
        const int n = 64;
        var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                float a = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                t.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
            }
        t.Apply();
        _glow = t;
        return t;
    }

    void Start()
    {
        TableSurface surface = GetComponentInParent<TableSurface>();
        if (surface == null) surface = FindObjectOfType<TableSurface>();
        var box = GetComponent<BoxCollider>();
        if (surface == null || box == null) { enabled = false; return; }

        Shader sh = Shader.Find("Sprites/Default");
        _root = new GameObject("BenderaFinish");
        _root.transform.SetParent(surface.transform, false);

        // Pusat zona -> koordinat bidang meja
        Vector3 centerWorld = transform.TransformPoint(box.center);
        Vector2 c = surface.WorldToPlane(centerWorld);
        float y = surface.surfaceHeight + 0.02f;

        // Area kotak-kotak di lantai zona
        Vector3 size = box.size;
        Vector3 ls = transform.lossyScale;
        float w = Mathf.Max(0.5f, size.x * ls.x), d = Mathf.Max(0.5f, size.z * ls.z);
        // Sorotan emas lembut di bawah pad, lalu tepi emas, supaya finish menonjol dari papan.
        _glowMat = new Material(sh) { mainTexture = Glow(), color = new Color(Gold.r, Gold.g, Gold.b, 0.55f) };
        var glow = GameObject.CreatePrimitive(PrimitiveType.Quad);
        Destroy(glow.GetComponent<Collider>());
        glow.name = "SorotFinish";
        glow.transform.SetParent(_root.transform, false);
        glow.transform.localPosition = new Vector3(c.x, y - 0.012f, c.y);
        glow.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        glow.transform.localScale = new Vector3(w + 2.4f, d + 2.4f, 1f);
        glow.GetComponent<Renderer>().sharedMaterial = _glowMat;
        glow.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        // Ikan melayang dan berputar pelan di atas keset finish (prefab Resources/FX/FinishFish, dibuat lewat menu
        // "Buat Prefab Ikan Finish"). Pengganti bendera hitam-putih lama.
        var fishPrefab = Resources.Load<GameObject>("FX/FinishFish");
        if (fishPrefab == null)
        {
            Debug.LogWarning("Prefab Resources/FX/FinishFish belum ada. Jalankan menu Tools > Maze Rivals > Buat Prefab Ikan Finish.");
            return;
        }
        _fish = Instantiate(fishPrefab, _root.transform, false).transform;
        _fish.name = "IkanFinish";
        foreach (var col in _fish.GetComponentsInChildren<Collider>()) Destroy(col);
        foreach (var r in _fish.GetComponentsInChildren<Renderer>()) { r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; }

        // Skala otomatis: panjang ikan kira-kira 70% sisi terpendek keset (maksimal 2.2).
        var rs = _fish.GetComponentsInChildren<Renderer>();
        if (rs.Length > 0)
        {
            Bounds bb = rs[0].bounds;
            foreach (var r in rs) bb.Encapsulate(r.bounds);
            float longest = Mathf.Max(bb.size.x, bb.size.z, 0.01f);
            float target = Mathf.Min(2.2f, Mathf.Min(w, d) * 0.7f);
            _fish.localScale *= target / longest;
        }
        _fishBase = new Vector3(c.x, y + 0.9f, c.y);
        _fish.localPosition = _fishBase;
    }

    void Update()
    {
        if (_glowMat != null)
        {
            float k = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 2.6f);
            _glowMat.color = new Color(Gold.r, Gold.g, Gold.b, Mathf.Lerp(0.35f, 0.75f, k));
        }
        if (_fish != null)
        {
            float t = Time.unscaledTime;
            _fish.localPosition = _fishBase + new Vector3(0f, Mathf.Sin(t * 2.2f) * 0.12f, 0f);
            _fish.localRotation = Quaternion.Euler(0f, t * 70f, 0f);
        }
    }

    void OnDestroy()
    {
        if (_root != null) Destroy(_root);
        if (_glowMat != null) Destroy(_glowMat);
    }
}
