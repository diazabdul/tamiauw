using UnityEngine;

namespace Tamiauw.Level3
{
    // Telur pecah saat disentuh bola: telur utuh disembunyikan, kuning telur licin + pecahan cangkang muncul.
    // Kembali utuh setiap ronde baru.
    public class TelurPecah : MonoBehaviour
    {
        public GameObject utuh;
        [Tooltip("Objek kuning telur + pecahan (berisi ZonaGenangan licin).")]
        public GameObject pecah;
        public float radius = 0.32f;

        bool _pecah;

        void OnEnable()
        {
            RoundManager.RoundStarted += Pulihkan;
            Pulihkan();
        }

        void OnDisable() => RoundManager.RoundStarted -= Pulihkan;

        void Pulihkan()
        {
            _pecah = false;
            if (utuh != null) utuh.SetActive(true);
            if (pecah != null) pecah.SetActive(false);
        }

        void FixedUpdate()
        {
            if (_pecah || !Level3Konteks.BolaDiMeja(out Rigidbody2D body)) return;

            Vector2 pusat = new Vector2(transform.localPosition.x, transform.localPosition.z);
            if ((body.position - pusat).magnitude > radius + Level3Konteks.RadiusBola) return;

            _pecah = true;
            if (utuh != null) utuh.SetActive(false);
            if (pecah != null) pecah.SetActive(true);
            Sfx.Play(SfxId.ZoneSlippery);
        }
    }
}
