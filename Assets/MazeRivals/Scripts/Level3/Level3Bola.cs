using UnityEngine;

namespace Tamiauw.Level3
{
    // Aturan bola khusus Level 3: kena pisau = nyawa berkurang tanpa respawn, bola terpental, lalu kebal sesaat.
    public class Level3Bola : MonoBehaviour
    {
        static Level3Bola _instance;

        [Header("Kena pisau")]
        [Tooltip("Kecepatan pental menjauhi bilah (sumbu X).")]
        public float kecepatanPental = 7.5f;
        [Tooltip("Sisa komponen Z kecepatan setelah terpental.")]
        [Range(0f, 1f)] public float sisaKecepatanZ = 0.3f;
        [Tooltip("Lama bola kebal setelah kena (detik).")]
        public float durasiKebal = 1.5f;

        float _kebalSampai;

        public static bool Kebal => _instance != null && Time.time < _instance._kebalSampai;
        public static float SisaKebal => _instance != null ? Mathf.Max(0f, _instance._kebalSampai - Time.time) : 0f;

        void OnEnable()
        {
            _instance = this;
            RoundManager.RoundStarted += ResetRonde;
        }

        void OnDisable()
        {
            if (_instance == this) _instance = null;
            RoundManager.RoundStarted -= ResetRonde;
        }

        void ResetRonde() => _kebalSampai = 0f;

        public static void KenaPisau(Vector2 pusatPisau)
        {
            if (_instance != null) _instance.Proses(pusatPisau);
        }

        void Proses(Vector2 pusatPisau)
        {
            RoundManager ronde = Level3Konteks.Ronde;
            if (ronde == null || !ronde.IsPlaying || Kebal) return;
            if (!Level3Konteks.BolaDiMeja(out Rigidbody2D body)) return;

            _kebalSampai = Time.time + durasiKebal;

            float arah = Mathf.Sign(body.position.x - pusatPisau.x);
            if (arah == 0f) arah = 1f;
            body.velocity = new Vector2(arah * kecepatanPental, body.velocity.y * sisaKecepatanZ);

            bool habis = ronde.LivesRemaining <= 1;
            Sfx.Play(SfxId.BallBumper);
            Level3Events.RaiseKenaPisau(Level3Konteks.Bola.transform.position, habis);
            ronde.OnBallHit();
        }
    }
}
