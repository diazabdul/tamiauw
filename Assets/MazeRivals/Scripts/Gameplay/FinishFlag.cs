using UnityEngine;

// Bendera finish: kotak bendera dan area kotak-kotak mint/krem di zona finish, bendera berkibar pelan.
// Dipasang otomatis oleh RoundManager pada FinishZone yang belum punya bendera. Visual saja, tidak memengaruhi gameplay.
public class FinishFlag : MonoBehaviour
{
    const int Cols = 12, Rows = 5;
    const float FlagW = 1.5f, FlagH = 0.9f;

    GameObject _root;
    Mesh _mesh;
    Vector3[] _base, _verts;

    static Texture2D _checker, _glow;
    static readonly Color Gold = new Color(1f, 0.82f, 0.25f);
    Material _glowMat, _rimMat;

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

    static Texture2D Checker()
    {
        if (_checker != null) return _checker;
        const int n = 64;
        var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat };
        Color a = new Color32(0x2B, 0x1E, 0x3F, 255), b = new Color32(0xFF, 0xF6, 0xE5, 255);   // ungu tua + krem: kontras dengan papan mint
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
                t.SetPixel(x, y, ((x / 16) + (y / 16)) % 2 == 0 ? a : b);
        t.Apply();
        _checker = t;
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

        _rimMat = new Material(sh) { color = Gold };
        var rim = GameObject.CreatePrimitive(PrimitiveType.Quad);
        Destroy(rim.GetComponent<Collider>());
        rim.name = "TepiFinish";
        rim.transform.SetParent(_root.transform, false);
        rim.transform.localPosition = new Vector3(c.x, y - 0.006f, c.y);
        rim.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        rim.transform.localScale = new Vector3(w + 0.28f, d + 0.28f, 1f);
        rim.GetComponent<Renderer>().sharedMaterial = _rimMat;
        rim.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        var padMat = new Material(sh) { mainTexture = Checker(), color = Color.white };
        padMat.mainTextureScale = new Vector2(w / 1.2f, d / 1.2f);
        var pad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        Destroy(pad.GetComponent<Collider>());
        pad.transform.SetParent(_root.transform, false);
        pad.transform.localPosition = new Vector3(c.x, y, c.y);
        pad.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        pad.transform.localScale = new Vector3(w, d, 1f);
        pad.GetComponent<Renderer>().sharedMaterial = padMat;
        pad.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        // Tiang di sudut zona (arah layar-atas)
        Vector3 polePos = new Vector3(c.x, y, c.y);
        var poleMat = new Material(sh) { color = new Color(1f, 0.96f, 0.90f) };
        var pole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        Destroy(pole.GetComponent<Collider>());
        pole.transform.SetParent(_root.transform, false);
        pole.transform.localPosition = polePos + new Vector3(0, 0.9f, 0);
        pole.transform.localScale = new Vector3(0.08f, 0.9f, 0.08f);
        pole.GetComponent<Renderer>().sharedMaterial = poleMat;
        var ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Destroy(ball.GetComponent<Collider>());
        ball.transform.SetParent(_root.transform, false);
        ball.transform.localPosition = polePos + new Vector3(0, 1.82f, 0);
        ball.transform.localScale = Vector3.one * 0.16f;
        ball.GetComponent<Renderer>().sharedMaterial = new Material(sh) { color = new Color(0.98f, 0.8f, 0.45f) };

        // Bendera berkibar
        var flag = new GameObject("Kain");
        flag.transform.SetParent(_root.transform, false);
        flag.transform.localPosition = polePos + new Vector3(0, 1.75f - FlagH, 0);
        _mesh = BuildFlagMesh();
        flag.AddComponent<MeshFilter>().sharedMesh = _mesh;
        var r = flag.AddComponent<MeshRenderer>();
        var flagMat = new Material(sh) { mainTexture = Checker(), color = Color.white };
        flagMat.mainTextureScale = new Vector2(2f, 1.2f);
        r.sharedMaterial = flagMat;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    Mesh BuildFlagMesh()
    {
        var verts = new Vector3[(Cols + 1) * (Rows + 1)];
        var uv = new Vector2[verts.Length];
        var tris = new int[Cols * Rows * 6];
        for (int j = 0; j <= Rows; j++)
            for (int i = 0; i <= Cols; i++)
            {
                int k = j * (Cols + 1) + i;
                verts[k] = new Vector3(0.04f + i / (float)Cols * FlagW, j / (float)Rows * FlagH, 0f);
                uv[k] = new Vector2(i / (float)Cols, j / (float)Rows);
            }
        int t = 0;
        for (int j = 0; j < Rows; j++)
            for (int i = 0; i < Cols; i++)
            {
                int a = j * (Cols + 1) + i, b = a + 1, c = a + Cols + 1, d = c + 1;
                tris[t++] = a; tris[t++] = c; tris[t++] = b; tris[t++] = b; tris[t++] = c; tris[t++] = d;
            }
        _base = (Vector3[])verts.Clone();
        _verts = verts;
        var m = new Mesh { name = "Kain" };
        m.vertices = verts; m.uv = uv; m.triangles = tris; m.RecalculateBounds();
        return m;
    }

    void Update()
    {
        if (_glowMat != null)
        {
            float k = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 2.6f);
            _glowMat.color = new Color(Gold.r, Gold.g, Gold.b, Mathf.Lerp(0.35f, 0.75f, k));
        }
        if (_mesh == null) return;
        float t = Time.time * 3f;
        for (int k = 0; k < _verts.Length; k++)
        {
            Vector3 p = _base[k];
            float reach = p.x / FlagW;   // makin jauh dari tiang, makin bergelombang
            p.z = Mathf.Sin(p.x * 5f - t) * 0.12f * reach;
            p.y += Mathf.Sin(p.x * 4f - t * 1.2f) * 0.03f * reach;
            _verts[k] = p;
        }
        _mesh.vertices = _verts;
        _mesh.RecalculateBounds();
    }

    void OnDestroy()
    {
        if (_root != null) Destroy(_root);
        if (_glowMat != null) Destroy(_glowMat);
        if (_rimMat != null) Destroy(_rimMat);
    }
}
