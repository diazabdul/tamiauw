using UnityEngine;

namespace Tamiauw.Level3
{
    // TableSurface hanya mengenal persegi panjang (papan + gagang). Komponen ini menjatuhkan bola
    // saat pusatnya keluar dari bentuk asli papan (sudut membulat, sisi gagang), dengan menggeser
    // body 2D bola keluar dari batas TableSurface sehingga BallController memulai jatuh seperti biasa.
    // Berjalan SEBELUM BallController (-50) agar geseran terbaca di FixedUpdate yang sama, tanpa lompatan visual.
    [DefaultExecutionOrder(-60)]
    public class BatasPapanTelenan : MonoBehaviour
    {
        [SerializeField] Level3TelenanPisauLayout layout;
        [SerializeField] TableSurface surface;

        BallController _ball;
        Plane2DWorld _world;

        void FixedUpdate()
        {
            if (layout == null || surface == null) return;
            if (!CariReferensi()) return;
            if (_ball.State != BallState.OnTable) return;

            Rigidbody2D body = _world.Body;
            Vector2 p = body.position;
            if (layout.DiAtasPapan(p)) return;

            // Geser ke luar sisi Z terdekat dari kotak TableSurface.
            float sisi = p.y >= surface.center.y ? 1f : -1f;
            body.position = new Vector2(p.x, surface.center.y + sisi * (surface.size.y * 0.5f + 1f));
        }

        // Bola dan dunia 2D baru ada setelah RoundManager memuat level; dicari ulang bila hilang.
        bool CariReferensi()
        {
            if (_ball == null) _ball = FindObjectOfType<BallController>();
            if (_world == null) _world = FindObjectOfType<Plane2DWorld>();
            return _ball != null && _world != null && _world.Body != null;
        }
    }
}
