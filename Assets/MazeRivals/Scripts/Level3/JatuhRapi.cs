using UnityEngine;

namespace Tamiauw.Level3
{
    // Saat bola mulai jatuh, collider 3D-nya berupa trigger sehingga bisa menembus papan yang miring.
    // Komponen ini menggeser bola sedikit demi sedikit selama ia masih setinggi papan:
    // - jatuh ke lubang: pusat bola dijaga di dalam lubang supaya tubuhnya tidak menembus dinding lubang;
    // - jatuh dari tepi: bola didorong keluar sampai seluruh tubuhnya bebas dari papan.
    [DefaultExecutionOrder(-40)]
    public class JatuhRapi : MonoBehaviour
    {
        public Level3TelenanPisauLayout layout;
        public TableSurface surface;
        [Tooltip("Geseran maksimal per langkah fisika (unit).")]
        public float langkahMaks = 0.15f;

        enum Mode { Tidak, Lubang, Tepi }

        Mode _mode;
        BallState _stateSebelum = BallState.Unbound;
        Vector2 _pusatLubang;
        float _radiusLubang;
        Rigidbody _rb;

        void FixedUpdate()
        {
            BallController bola = Level3Konteks.Bola;
            if (bola == null || layout == null || surface == null) return;

            BallState state = bola.State;
            if (state == BallState.Falling && _stateSebelum != BallState.Falling) Mulai(bola);
            _stateSebelum = state;
            if (state != BallState.Falling || _mode == Mode.Tidak) return;

            if (_rb == null) _rb = bola.GetComponent<Rigidbody>();
            float r = bola.Radius;
            Vector3 lokal = surface.transform.InverseTransformPoint(_rb.position);

            // Sudah sepenuhnya di bawah papan: selesai.
            if (lokal.y < surface.surfaceHeight - layout.tebalPapan - r)
            {
                _mode = Mode.Tidak;
                return;
            }

            Vector2 p = new Vector2(lokal.x, lokal.z);
            Vector2 target = p;
            const float celah = 0.03f;

            if (_mode == Mode.Lubang)
            {
                float maks = Mathf.Max(0f, _radiusLubang - r - celah);
                Vector2 d = p - _pusatLubang;
                if (d.magnitude > maks) target = _pusatLubang + d.normalized * maks;
            }
            else
            {
                Vector2 q = layout.TitikTerdekatDiPapan(p);
                Vector2 d = p - q;
                float jarak = d.magnitude;
                Vector2 keluar = jarak > 1e-4f ? d / jarak : (p - (layout.BatasMin + layout.BatasMax) * 0.5f).normalized;
                if (jarak < r + celah) target = q + keluar * (r + celah);
            }

            Vector2 geser = Vector2.ClampMagnitude(target - p, langkahMaks);
            if (geser.sqrMagnitude < 1e-8f) return;
            _rb.position += surface.transform.TransformVector(new Vector3(geser.x, 0f, geser.y));
        }

        void Mulai(BallController bola)
        {
            Vector2 p = surface.WorldToPlane(bola.transform.position);
            _mode = layout.CariLubang(p, 0.15f, out _pusatLubang, out _radiusLubang) ? Mode.Lubang : Mode.Tepi;
        }
    }
}
