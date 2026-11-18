using UnityEngine;

// Animasi visual pad boost: tiga chevron menyala bergantian searah pad (belakang ke depan).
// Saat bola ada di atas pad, animasi mempercepat dan menyala putih-kuning (kilatan).
// Hanya visual: membaca posisi bola, tidak mengubah fisika atau skrip gameplay lain.
public class BoostPadAnimator : MonoBehaviour
{
    public Renderer[] chevrons;
    public Vector2 halfSize = new Vector2(1.3f, 1.75f);   // setengah lebar (x) dan setengah panjang (z) pad, ruang lokal
    public Color dimColor = new Color(1f, 0.55f, 0.25f);
    public Color brightColor = new Color(1f, 0.97f, 0.6f);
    public float period = 1.1f;                           // detik per siklus normal
    public float boostedPeriod = 0.45f;

    MaterialPropertyBlock _mpb;
    float _phase;
    float _hot;                                           // 0..1, naik saat bola di atas pad
    Transform _ball;
    float _nextFind;

    void Awake() { _mpb = new MaterialPropertyBlock(); }

    void Update()
    {
        if (chevrons == null || chevrons.Length == 0) return;

        if (_ball == null && Time.time >= _nextFind)
        {
            _nextFind = Time.time + 0.5f;
            GameObject b = null;
            try { b = GameObject.FindWithTag("Ball"); } catch { }
            if (b != null) _ball = b.transform;
        }

        bool on = false;
        if (_ball != null)
        {
            Vector3 p = transform.InverseTransformPoint(_ball.position);
            on = Mathf.Abs(p.x) < halfSize.x && Mathf.Abs(p.z) < halfSize.y;
        }
        _hot = Mathf.MoveTowards(_hot, on ? 1f : 0f, Time.deltaTime * (on ? 8f : 2.5f));

        float per = Mathf.Lerp(period, boostedPeriod, _hot);
        _phase += Time.deltaTime / per;
        int n = chevrons.Length;
        for (int i = 0; i < n; i++)
        {
            // chevron i menyala saat fase melewati i/n; lalu meredup
            float t = Mathf.Repeat(_phase - (float)i / n, 1f);
            float glow = Mathf.Pow(Mathf.Clamp01(1f - t * 1.6f), 1.5f);
            glow = Mathf.Max(glow, _hot * 0.35f);
            Color c = Color.Lerp(dimColor, brightColor, glow);
            _mpb.SetColor("_Color", c);
            chevrons[i].SetPropertyBlock(_mpb);
            // sedikit membesar saat menyala
            float s = 1f + 0.12f * glow;
            chevrons[i].transform.localScale = new Vector3(s, 1f, s);
        }
    }
}
