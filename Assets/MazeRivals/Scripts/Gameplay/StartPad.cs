using UnityEngine;

// Penanda titik start bola: cakram oranye, cincin, dan tapak kaki di lantai papan, plus cincin putus-putus yang berputar pelan.
// Dibuat otomatis oleh RoundManager (StartPad.Ensure) saat level dimuat, jadi level tidak perlu diedit. Visual saja.
// Meredup saat bola meninggalkan titik start, dan menyala lagi saat bola kembali (respawn / ronde baru).
public class StartPad : MonoBehaviour
{
    static readonly Color Orange = new Color(1f, 0.54f, 0.12f, 1f);
    const float IdleAlpha = 0.45f;

    Transform _ring;
    Renderer[] _renders;
    Material _baseMat, _ringMat;
    Vector3 _centerWorld;
    BallController _ball;
    float _diameter = 2.2f;
    float _alpha = 1f;

    static Texture2D _baseTex, _ringTex;

    public static StartPad Ensure(TableSurface surface, Vector2 planePos)
    {
        if (surface == null) return null;
        var existing = surface.GetComponentInChildren<StartPad>(true);
        if (existing != null) { existing.transform.localPosition = new Vector3(planePos.x, surface.surfaceHeight + 0.025f, planePos.y); return existing; }

        var go = new GameObject("PenandaStart");
        go.transform.SetParent(surface.transform, false);
        go.transform.localPosition = new Vector3(planePos.x, surface.surfaceHeight + 0.025f, planePos.y);
        return go.AddComponent<StartPad>();
    }

    void Start()
    {
        _ball = FindObjectOfType<BallController>();
        if (_ball != null) _diameter = Mathf.Clamp(_ball.Radius * 4.6f, 1.6f, 3.4f);

        Shader sh = Shader.Find("Sprites/Default");
        _baseMat = new Material(sh) { mainTexture = BaseTex(), color = Color.white };
        _ringMat = new Material(sh) { mainTexture = RingTex(), color = Color.white };

        var baseQuad = Quad("Dasar", _baseMat, 0f);
        _ring = Quad("CincinPutus", _ringMat, 0.004f).transform;
        _renders = new[] { baseQuad.GetComponent<Renderer>(), _ring.GetComponent<Renderer>() };
        _centerWorld = transform.position;
    }

    GameObject Quad(string name, Material mat, float lift)
    {
        var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
        q.name = name;
        Destroy(q.GetComponent<Collider>());
        q.transform.SetParent(transform, false);
        q.transform.localPosition = new Vector3(0f, lift, 0f);
        q.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        q.transform.localScale = new Vector3(_diameter, _diameter, 1f);
        var r = q.GetComponent<Renderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        return q;
    }

    void Update()
    {
        if (_renders == null) return;

        // Terang saat bola ada di titik start, redup saat bola sudah pergi.
        float target = 1f;
        if (_ball != null && _ball.gameObject.activeInHierarchy)
        {
            Vector3 d = _ball.transform.position - transform.position;
            d.y = 0f;
            target = d.magnitude < _diameter * 0.6f ? 1f : IdleAlpha;
        }
        _alpha = Mathf.MoveTowards(_alpha, target, Time.unscaledDeltaTime * 2f);

        float t = Time.unscaledTime;
        float pulse = 1f + 0.04f * Mathf.Sin(t * 3.2f);
        _ring.localRotation = Quaternion.Euler(90f, 0f, 0f) * Quaternion.Euler(0f, 0f, t * 25f);
        _ring.localScale = new Vector3(_diameter * pulse, _diameter * pulse, 1f);

        var c = new Color(1f, 1f, 1f, _alpha);
        _baseMat.color = c;
        _ringMat.color = c;
    }

    void OnDestroy()
    {
        if (_baseMat != null) Destroy(_baseMat);
        if (_ringMat != null) Destroy(_ringMat);
    }

    // ---------------- tekstur dibuat lewat kode (tanpa aset) ----------------

    const int N = 256;

    static Texture2D NewTex()
    {
        var t = new Texture2D(N, N, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        return t;
    }

    static float Soft(float dist, float edge) => Mathf.Clamp01(edge - dist);   // tepi halus 1 piksel

    static Texture2D BaseTex()
    {
        if (_baseTex != null) return _baseTex;
        var t = NewTex();
        var px = new Color[N * N];
        // Koordinat -1..1 dengan pusat di tengah.
        Vector2[] toes = { new Vector2(-0.30f, 0.12f), new Vector2(-0.11f, 0.28f), new Vector2(0.11f, 0.28f), new Vector2(0.30f, 0.12f) };
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                Vector2 p = new Vector2((x + 0.5f) / N * 2f - 1f, (y + 0.5f) / N * 2f - 1f);
                float r = p.magnitude;
                float px1 = N * 0.5f;   // piksel per satuan

                float disk = Soft((r - 0.80f) * px1, 1f) * 0.28f;                          // cakram lembut
                float ring = Soft(Mathf.Abs(r - 0.70f) * px1 - 0.04f * px1, 1f);           // cincin solid
                float paw = 0f;
                // bantalan utama (elips) + empat jari
                Vector2 pp = new Vector2(p.x / 0.27f, (p.y + 0.12f) / 0.20f);
                paw = Mathf.Max(paw, Soft((pp.magnitude - 1f) * 0.2f * px1, 1f));
                foreach (var toe in toes)
                {
                    Vector2 q = new Vector2((p.x - toe.x) / 0.085f, (p.y - toe.y) / 0.11f);
                    paw = Mathf.Max(paw, Soft((q.magnitude - 1f) * 0.095f * px1, 1f));
                }
                float a = Mathf.Max(disk, Mathf.Max(ring, paw));
                px[y * N + x] = new Color(Orange.r, Orange.g, Orange.b, a);
            }
        t.SetPixels(px);
        t.Apply();
        _baseTex = t;
        return t;
    }

    static Texture2D RingTex()
    {
        if (_ringTex != null) return _ringTex;
        var t = NewTex();
        var px = new Color[N * N];
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                Vector2 p = new Vector2((x + 0.5f) / N * 2f - 1f, (y + 0.5f) / N * 2f - 1f);
                float r = p.magnitude;
                float ang = Mathf.Atan2(p.y, p.x) / (Mathf.PI * 2f) + 1f;
                bool dash = (ang * 20f) % 1f < 0.55f;
                float band = Soft((Mathf.Abs(r - 0.92f) - 0.045f) * N * 0.5f, 1f);
                px[y * N + x] = new Color(Orange.r, Orange.g, Orange.b, dash ? band : 0f);
            }
        t.SetPixels(px);
        t.Apply();
        _ringTex = t;
        return t;
    }
}
