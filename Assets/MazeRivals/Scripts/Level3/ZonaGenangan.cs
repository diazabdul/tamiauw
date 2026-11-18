using UnityEngine;

namespace Tamiauw.Level3
{
    // Genangan elips (kecap = lengket, minyak/kuning telur = licin). Selama bola di dalam:
    // drag bola diganti, dan dorongan pemain bola dikurangi dengan gaya lawan.
    // Berjalan SETELAH BallController (-50) supaya drag yang disetelnya tertimpa di langkah fisika yang sama.
    [DefaultExecutionOrder(-40)]
    public class ZonaGenangan : MonoBehaviour
    {
        [Tooltip("Setengah sumbu elips (x, z).")]
        public Vector2 radius = new Vector2(1.5f, 0.72f);
        [Tooltip("Pengali drag dasar bola (GameConfig.ballLinearDrag). Kecap ~3, minyak ~0.05.")]
        public float pengaliDrag = 3f;
        [Tooltip("Sisa kontrol pemain bola (1 = normal). Kecap ~0.75, minyak ~0.28.")]
        [Range(0f, 1f)] public float kontrolPemain = 0.75f;
        public SfxId suaraMasuk = SfxId.ZoneSticky;

        bool _diDalam;

        public bool BolaDiDalam => _diDalam;

        void OnDisable() => _diDalam = false;

        void FixedUpdate()
        {
            if (!Level3Konteks.BolaDiMeja(out Rigidbody2D body))
            {
                _diDalam = false;
                return;
            }

            // Lewat posisi dunia, jadi tetap benar walau genangan berada di dalam objek lain (mis. kuning telur).
            Vector2 pusat = Level3Konteks.KePlane(transform.position);
            Vector2 d = body.position - pusat;
            float nx = d.x / Mathf.Max(0.01f, radius.x), nz = d.y / Mathf.Max(0.01f, radius.y);
            bool masuk = nx * nx + nz * nz <= 1f;
            if (masuk && !_diDalam && suaraMasuk != SfxId.None) Sfx.Play(suaraMasuk);
            _diDalam = masuk;
            if (!masuk) return;

            GameConfig cfg = Level3Konteks.Config;
            float dragDasar = cfg != null ? cfg.ballLinearDrag : 0.3f;
            body.drag = dragDasar * pengaliDrag;

            // BallController mendorong dengan (-move) * ballPushForce; sebagian dibatalkan di sini.
            if (kontrolPemain < 1f && cfg != null && InputProvider.Instance != null)
            {
                IBallInput input = InputProvider.Instance.BallInput;
                if (input != null)
                {
                    Vector2 move = input.Move;
                    if (move.sqrMagnitude > 0.01f)
                        body.AddForce(new Vector2(move.x, move.y) * cfg.ballPushForce * (1f - kontrolPemain));
                }
            }
        }
    }
}
