using UnityEngine;

/// <summary>
/// Syal kecil berwarna di leher kucing BOLA, supaya langsung beda dari kucing MEJA.
/// Warnanya mengikuti warna bola. Dibuat lewat kode (cincin + ujung syal), menempel di tulang Kepala.
/// Ukuran dalam satuan model (sebelum skala 5).
/// </summary>
public class CatScarf : MonoBehaviour
{
    public Color color = new Color(0.97f, 0.59f, 0.24f);
    public Vector3 neckPos = new Vector3(0f, 0.6f, 0.03f);
    [Tooltip("Geser dari asal tulang Kepala (leher), satuan model.")]
    public Vector3 neckOffset = new Vector3(0f, -0.02f, 0f);
    public float radius = 0.2f;
    public float tube = 0.06f;

    Material _mat;
    Transform _root;

    void Start()
    {
        Transform head = FindDeep(transform, "Kepala");
        Transform modelRoot = transform;
        _root = new GameObject("Syal").transform;
        Transform parent = head != null ? head : transform;
        _root.SetParent(parent, false);
        // letakkan di posisi leher (ruang model), dengan orientasi model, lalu biarkan ikut tulang kepala
        _root.position = head != null ? head.position + modelRoot.TransformVector(neckOffset) : modelRoot.TransformPoint(neckPos);
        _root.rotation = modelRoot.rotation;

        _mat = new Material(Shader.Find("Standard"));
        _mat.SetFloat("_Glossiness", 0.15f);
        _mat.color = color;
        _mat.mainTexture = Gingham();

        var ring = new GameObject("Cincin");
        ring.transform.SetParent(_root, false);
        ring.transform.localPosition = Vector3.zero;
        ring.transform.localRotation = Quaternion.identity;
        ring.AddComponent<MeshFilter>().sharedMesh = Torus(radius, tube, 24, 10);
        ring.AddComponent<MeshRenderer>().sharedMaterial = _mat;

        // ujung syal menjuntai di dada (menghadap +Z model)
        var tail = GameObject.CreatePrimitive(PrimitiveType.Cube);
        tail.name = "Ujung";
        Destroy(tail.GetComponent<Collider>());
        tail.transform.SetParent(_root, false);
        tail.transform.localPosition = new Vector3(0.12f, -0.14f, radius * 0.95f);
        tail.transform.localRotation = Quaternion.Euler(-10f, 0f, 8f);
        tail.transform.localScale = new Vector3(0.12f, 0.26f, 0.045f);
        tail.GetComponent<Renderer>().sharedMaterial = _mat;
    }

    public void SetColor(Color c)
    {
        color = c;
        if (_mat != null) _mat.color = c;
    }

    // motif kotak-kotak putih-abu (dikalikan warna syal), supaya beda juga bagi pemain buta warna
    static Texture2D _gingham;
    static Texture2D Gingham()
    {
        if (_gingham != null) return _gingham;
        const int N = 32;
        _gingham = new Texture2D(N, N, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear };
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                bool a = x < N / 2, b = y < N / 2;
                float v = (a && b) ? 0.55f : (a || b) ? 0.8f : 1f;
                _gingham.SetPixel(x, y, new Color(v, v, v, 1f));
            }
        _gingham.Apply();
        return _gingham;
    }

    static Transform FindDeep(Transform t, string name)
    {
        foreach (Transform c in t.GetComponentsInChildren<Transform>(true))
            if (c.name == name) return c;
        return null;
    }

    static Mesh Torus(float R, float r, int seg, int sides)
    {
        var verts = new Vector3[(seg + 1) * (sides + 1)];
        var uvs = new Vector2[verts.Length];
        var tris = new int[seg * sides * 6];
        for (int i = 0; i <= seg; i++)
        {
            float a = i / (float)seg * Mathf.PI * 2f;
            Vector3 center = new Vector3(Mathf.Cos(a) * R, 0f, Mathf.Sin(a) * R);
            Vector3 outward = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
            for (int j = 0; j <= sides; j++)
            {
                float b = j / (float)sides * Mathf.PI * 2f;
                uvs[i * (sides + 1) + j] = new Vector2(i / (float)seg * 6f, j / (float)sides * 1f);
                verts[i * (sides + 1) + j] = center + outward * (Mathf.Cos(b) * r) + Vector3.up * (Mathf.Sin(b) * r);
            }
        }
        int t = 0;
        for (int i = 0; i < seg; i++)
            for (int j = 0; j < sides; j++)
            {
                int a0 = i * (sides + 1) + j, a1 = (i + 1) * (sides + 1) + j;
                tris[t++] = a0; tris[t++] = a0 + 1; tris[t++] = a1;
                tris[t++] = a1; tris[t++] = a0 + 1; tris[t++] = a1 + 1;
            }
        var m = new Mesh { name = "SyalCincin", vertices = verts, uv = uvs, triangles = tris };
        m.RecalculateNormals();
        m.RecalculateBounds();
        return m;
    }
}
