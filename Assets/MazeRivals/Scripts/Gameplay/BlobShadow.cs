using UnityEngine;

// Bayangan bulat lembut (pengganti shadow dinamis) untuk tampilan kartun.
// - Mode permukaan miring: surface diisi (mis. MejaPivot); bayangan menempel di bidang papan, bergerak dan miring bersama papan.
// - Mode statis: surface kosong; bayangan datar di ketinggian worldY.
[DisallowMultipleComponent]
public class BlobShadow : MonoBehaviour
{
    public Transform surface;          // bidang tempat bayangan menempel (null = bidang datar worldY)
    public float worldY;               // dipakai bila surface kosong
    public float size = 2f;            // diameter bayangan
    public float groundOffset = 0f;    // jarak pusat objek ke bidang, searah normal
    public float maxHeight = 3f;       // bayangan disembunyikan bila objek lebih tinggi dari ini di atas bidang
    public float staticLift = 0.5f;    // bidang konter statis: ubin punya ketebalan, jadi diangkat lebih tinggi
    public float lift = 0.16f;         // diangkat sedikit agar tidak z-fight
    public Color color = new Color(0.04f, 0.06f, 0.16f, 0.6f);
    public Vector2 offsetFraction = new Vector2(0.12f, 0.2f);   // geser bayangan (x kiri-kanan, z ke arah kamera) sebagai pecahan size agar tidak tertutup objek
    public bool useBallRadius;         // groundOffset diambil dari BallController.Radius

    static Sprite _sprite;
    Transform _quad;
    SpriteRenderer _sr;
    BallController _ball;

    static Sprite GetSprite()
    {
        if (_sprite != null) return _sprite;
        const int n = 64;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n / 2f, n / 2f)) / (n / 2f);
                float a = 1f - Mathf.SmoothStep(0.45f, 1f, d);   // bagian tengah penuh, tepi lembut
                tex.SetPixel(x, y, new Color(1, 1, 1, a));
            }
        tex.Apply();
        _sprite = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n);
        return _sprite;
    }

    void OnEnable()
    {
        if (_quad == null)
        {
            var go = new GameObject("BlobShadow");
            _quad = go.transform;
            _sr = go.AddComponent<SpriteRenderer>();
            _sr.sprite = GetSprite();
            _sr.sortingOrder = 5;
        }
        _quad.gameObject.SetActive(true);
        _ball = GetComponent<BallController>();
        Place();
    }

    void OnDisable() { if (_quad != null) _quad.gameObject.SetActive(false); }
    void OnDestroy() { if (_quad != null) Destroy(_quad.gameObject); }
    void LateUpdate() { Place(); }

    void Place()
    {
        if (_quad == null) return;
        Vector3 p = transform.position;
        Vector3 n, pos;
        bool visible;
        if (surface != null)
        {
            n = surface.up;
            float off = useBallRadius && _ball != null ? _ball.Radius : groundOffset;
            pos = p - n * off;                                          // dasar objek di bidang papan
            visible = Vector3.Dot(p - surface.position, n) > -1f;      // hilang bila bola jatuh dari papan
        }
        else
        {
            n = Vector3.up;
            pos = new Vector3(p.x, worldY, p.z);
            visible = p.y - worldY <= maxHeight;
        }
        Vector3 right = surface != null ? surface.right : Vector3.right;
        Vector3 fwd = surface != null ? surface.forward : Vector3.forward;
        pos += (right * offsetFraction.x + fwd * offsetFraction.y) * size;
        _quad.position = pos + n * (surface != null ? lift : staticLift);
        _quad.rotation = (surface != null ? surface.rotation : Quaternion.identity) * Quaternion.Euler(90f, 0f, 0f);
        _quad.localScale = Vector3.one * size;
        _sr.color = color;
        _quad.gameObject.SetActive(visible);
    }
}

// Bola dibuat saat Play, jadi bayangannya dipasang saat runtime: terus mencari BallController tanpa BlobShadow.
public class BallBlobShadowSpawner : MonoBehaviour
{
    public Transform surface;
    public float size = 2.6f;
    public Color color = new Color(0.04f, 0.06f, 0.16f, 0.6f);

    void Update()
    {
        foreach (BallController b in FindObjectsOfType<BallController>())
        {
            if (b.GetComponent<BlobShadow>() != null) continue;
            var bs = b.gameObject.AddComponent<BlobShadow>();
            bs.surface = surface;
            bs.useBallRadius = true;
            bs.size = size;
            bs.color = color;
        }
    }
}
