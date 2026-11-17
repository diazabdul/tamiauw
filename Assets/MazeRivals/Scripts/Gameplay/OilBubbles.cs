using UnityEngine;

// Gelembung kartun yang muncul dari genangan minyak, naik pelan, lalu pecah.
// Murni tampilan: tidak ada collider, tidak membaca atau mengubah logika gameplay.
public class OilBubbles : MonoBehaviour
{
    public Material material;
    public float radius = 1.5f;     // sebaran gelembung di atas blob (unit lokal)
    public int count = 7;
    public float riseHeight = 0.9f;
    public Vector2 lifeRange = new Vector2(1.6f, 2.6f);
    public Vector2 sizeRange = new Vector2(0.55f, 0.95f);

    class Bubble
    {
        public Transform tr; public Renderer rend;
        public float t, life, size, wobble; public Vector2 pos;
    }
    Bubble[] _b;
    Mesh _quad;
    MaterialPropertyBlock _mpb;
    Camera _cam;

    void Start()
    {
        _mpb = new MaterialPropertyBlock();
        _quad = new Mesh { name = "BubbleQuad" };
        _quad.vertices = new[] { new Vector3(-.5f, -.5f, 0), new Vector3(.5f, -.5f, 0), new Vector3(.5f, .5f, 0), new Vector3(-.5f, .5f, 0) };
        _quad.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) };
        _quad.triangles = new[] { 0, 2, 1, 0, 3, 2 };
        _quad.RecalculateBounds();
        _b = new Bubble[count];
        for (int i = 0; i < count; i++)
        {
            var g = new GameObject("Gelembung_" + i);
            g.transform.SetParent(transform, false);
            g.AddComponent<MeshFilter>().sharedMesh = _quad;
            var r = g.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            _b[i] = new Bubble { tr = g.transform, rend = r };
            Respawn(_b[i]);
            _b[i].t = Random.value * _b[i].life;   // awal acak agar tidak serentak
        }
    }

    void Respawn(Bubble b)
    {
        Vector2 p = Random.insideUnitCircle * radius * 0.7f;
        b.pos = p; b.t = 0f;
        b.life = Random.Range(lifeRange.x, lifeRange.y);
        b.size = Random.Range(sizeRange.x, sizeRange.y);
        b.wobble = Random.value * 6.28f;
    }

    void LateUpdate()
    {
        if (_cam == null) _cam = Camera.main;
        Quaternion face = _cam != null ? _cam.transform.rotation : Quaternion.identity;
        for (int i = 0; i < _b.Length; i++)
        {
            Bubble b = _b[i];
            b.t += Time.deltaTime;
            if (b.t >= b.life) Respawn(b);
            float k = b.t / b.life;
            float grow = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(k / 0.25f));
            float pop = k > 0.85f ? (k - 0.85f) / 0.15f : 0f;         // fase pecah
            float s = b.size * grow * (1f + 0.35f * pop);
            float a = 1f - pop;
            Vector3 lp = new Vector3(b.pos.x + Mathf.Sin(b.wobble + k * 5f) * 0.06f,
                                     0.2f + riseHeight * k, b.pos.y);
            b.tr.localPosition = lp;
            b.tr.rotation = face;
            b.tr.localScale = new Vector3(s, s, 1f) * 1f;
            _mpb.SetColor("_Color", new Color(1f, 1f, 1f, a));
            b.rend.SetPropertyBlock(_mpb);
        }
    }
}
