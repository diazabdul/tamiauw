using UnityEngine;

// Efek visual blob lem: blob bernapas pelan (kenyal) dan tetesan kecil melompat lalu jatuh kembali (plop).
// Murni tampilan: tidak ada collider dan tidak membaca atau mengubah logika gameplay.
public class GlueFx : MonoBehaviour
{
    public Material dotMaterial;
    public Transform blob;            // mesh blob yang dibuat bernapas (boleh kosong)
    public float radius = 1.1f;
    public int count = 4;
    public float jumpHeight = 0.7f;
    public Vector2 airTime = new Vector2(0.7f, 1.1f);
    public Vector2 sizeRange = new Vector2(0.35f, 0.6f);
    public float breathAmount = 0.05f;

    class Dot { public Transform tr; public Renderer rend; public float t, air, wait, size; public Vector2 pos; }
    Dot[] _d; Mesh _quad; Camera _cam; Vector3 _blobScale = Vector3.one; float _ph;

    void Start()
    {
        _ph = Random.value * 6.28f;
        if (blob != null) _blobScale = blob.localScale;
        _quad = new Mesh { name = "DotQuad" };
        _quad.vertices = new[] { new Vector3(-.5f, -.5f, 0), new Vector3(.5f, -.5f, 0), new Vector3(.5f, .5f, 0), new Vector3(-.5f, .5f, 0) };
        _quad.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) };
        _quad.triangles = new[] { 0, 2, 1, 0, 3, 2 };
        _quad.RecalculateBounds();
        _d = new Dot[count];
        for (int i = 0; i < count; i++)
        {
            var g = new GameObject("Tetes_" + i);
            g.transform.SetParent(transform, false);
            g.AddComponent<MeshFilter>().sharedMesh = _quad;
            var r = g.AddComponent<MeshRenderer>();
            r.sharedMaterial = dotMaterial;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            _d[i] = new Dot { tr = g.transform, rend = r };
            Respawn(_d[i]);
            _d[i].wait = Random.value * 2f;
        }
    }

    void Respawn(Dot d)
    {
        d.pos = Random.insideUnitCircle * radius;
        d.t = 0f; d.air = Random.Range(airTime.x, airTime.y);
        d.wait = Random.Range(0.5f, 1.8f);
        d.size = Random.Range(sizeRange.x, sizeRange.y);
    }

    void LateUpdate()
    {
        if (blob != null)
        {
            float b = Mathf.Sin(Time.time * 1.6f + _ph);
            blob.localScale = new Vector3(_blobScale.x * (1f + breathAmount * 0.5f * b), _blobScale.y * (1f - breathAmount * b), _blobScale.z * (1f + breathAmount * 0.5f * b));
        }
        if (_cam == null) _cam = Camera.main;
        Quaternion face = _cam != null ? _cam.transform.rotation : Quaternion.identity;
        for (int i = 0; i < _d.Length; i++)
        {
            Dot d = _d[i];
            if (d.wait > 0f) { d.wait -= Time.deltaTime; d.rend.enabled = false; continue; }
            d.rend.enabled = true;
            d.t += Time.deltaTime;
            if (d.t >= d.air + 0.25f) { Respawn(d); d.rend.enabled = false; continue; }
            float k = Mathf.Clamp01(d.t / d.air);
            float h = 4f * k * (1f - k) * jumpHeight;                       // lompatan parabola
            float land = d.t > d.air ? (d.t - d.air) / 0.25f : 0f;           // fase gepeng saat mendarat
            float sx = d.size * (1f + 0.5f * Mathf.Sin(land * Mathf.PI));
            float sy = d.size * (1f - 0.4f * Mathf.Sin(land * Mathf.PI)) * (1f + 0.15f * Mathf.Sin(k * Mathf.PI));
            float a = d.t < 0.15f ? d.t / 0.15f : 1f - Mathf.Clamp01((land - 0.5f) / 0.5f);
            d.tr.localPosition = new Vector3(d.pos.x, 0.25f + h + sy * 0.3f, d.pos.y);
            d.tr.rotation = face;
            d.tr.localScale = new Vector3(sx, sy, 1f);
            var mpb = new MaterialPropertyBlock();
            mpb.SetColor("_Color", new Color(1f, 1f, 1f, a));
            d.rend.SetPropertyBlock(mpb);
        }
    }
}
