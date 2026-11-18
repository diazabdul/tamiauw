using UnityEngine;

namespace Tamiauw.Level3
{
    // Kaleng tuna: diam kecuali meja dimiringkan cukup curam, tetap tegak, bisa didorong bola, dan memantulkan
    // bola (bolak-balik). Tidak bisa keluar dari papan.
    [DefaultExecutionOrder(-40)]
    public class KalengGeser : BendaDinamis2D
    {
        public Level3TelenanPisauLayout layout;
        public float radius = 0.45f;
        [Tooltip("Kemiringan minimal (derajat) agar kaleng mulai meluncur.")]
        public float sudutMinGeser = 8f;
        [Tooltip("Drag saat meja landai: kaleng cepat berhenti setelah didorong.")]
        public float dragDiam = 10f;
        [Tooltip("Drag saat meluncur.")]
        public float dragGeser = 0.6f;

        Vector2 _terakhirAman;

        protected override void BuatCollider(GameObject go, PhysicsMaterial2D mat)
        {
            var c = go.AddComponent<CircleCollider2D>();
            c.radius = radius;
            c.sharedMaterial = mat;
        }

        protected override void ResetRonde()
        {
            base.ResetRonde();
            _terakhirAman = PosisiAwal;
        }

        void FixedUpdate()
        {
            if (!Siap()) return;

            if (Level3Konteks.SudutMiring() >= sudutMinGeser)
            {
                Body.drag = dragGeser;
                Body.AddForce(Level3Konteks.GravitasiBidang() * Body.mass);
            }
            else
            {
                Body.drag = dragDiam;
            }

            // Jangan sampai keluar papan (tepi terbuka, gagang): kembalikan ke posisi aman terakhir.
            Vector2 p = Body.position;
            if (AmanDiPapan(p)) _terakhirAman = p;
            else
            {
                Body.position = _terakhirAman;
                Body.velocity = -Body.velocity * 0.3f;
            }
        }

        bool AmanDiPapan(Vector2 p)
        {
            if (layout == null) return true;
            return layout.DiAtasPapan(p + new Vector2(radius, 0f)) && layout.DiAtasPapan(p - new Vector2(radius, 0f))
                && layout.DiAtasPapan(p + new Vector2(0f, radius)) && layout.DiAtasPapan(p - new Vector2(0f, radius))
                && !layout.CariLubang(p, 0f, out _, out _);
        }
    }
}
