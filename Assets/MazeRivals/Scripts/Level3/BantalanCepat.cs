using UnityEngine;

namespace Tamiauw.Level3
{
    // Bantalan cepat: selama bola di atasnya, kecepatan searah 'arah' dipaksa minimal 'kecepatanMin'.
    // Catatan: BallController membatasi kecepatan ke GameConfig.ballMaxSpeed tiap langkah, jadi efektifnya
    // bola melaju sekitar max(ballMaxSpeed, kecepatanMin) selama di atas bantalan.
    [DefaultExecutionOrder(-40)]
    public class BantalanCepat : MonoBehaviour
    {
        public Vector2 ukuran = new Vector2(1.9f, 2.1f);
        public Vector2 arah = new Vector2(-1f, 0f);
        public float kecepatanMin = 8.5f;

        [Header("Animasi panah")]
        public Transform[] panah;
        public float kecepatanPanah = 1.2f;
        public float jarakPanah = 0.55f;

        bool _diDalam;

        void FixedUpdate()
        {
            if (!Level3Konteks.BolaDiMeja(out Rigidbody2D body))
            {
                _diDalam = false;
                return;
            }

            Vector2 pusat = new Vector2(transform.localPosition.x, transform.localPosition.z);
            Vector2 d = body.position - pusat;
            bool masuk = Mathf.Abs(d.x) <= ukuran.x * 0.5f && Mathf.Abs(d.y) <= ukuran.y * 0.5f;
            if (masuk && !_diDalam) Sfx.Play(SfxId.ZoneBoostpad);
            _diDalam = masuk;
            if (!masuk) return;

            Vector2 a = arah.normalized;
            float v = Vector2.Dot(body.velocity, a);
            if (v < kecepatanMin) body.velocity += a * (kecepatanMin - v);
        }

        // Panah bergeser terus ke arah dorongan, lalu muncul lagi dari belakang.
        void Update()
        {
            if (panah == null || panah.Length == 0) return;
            Vector2 a = arah.normalized;
            float bentang = jarakPanah * panah.Length;
            for (int i = 0; i < panah.Length; i++)
            {
                if (panah[i] == null) continue;
                float s = Mathf.Repeat(Time.time * kecepatanPanah + i * jarakPanah, bentang) - bentang * 0.5f;
                Vector3 p = panah[i].localPosition;
                panah[i].localPosition = new Vector3(a.x * s, p.y, a.y * s);
            }
        }
    }
}
