using Tamiauw.Level3;
using UnityEngine;

namespace Tamiauw.Reaksi
{
    // Bola game (di Bootstrapper) dibuat tembus pandang selama Level 3 supaya Miauw di dalamnya terlihat.
    // Warna aksen kucing dari RoundManager dipertahankan, hanya alfanya diturunkan. Material asli
    // dikembalikan saat level ditutup, jadi level lain tidak terpengaruh.
    public class BolaKaca : MonoBehaviour
    {
        static readonly int ColorId = Shader.PropertyToID("_Color");

        public Material materialKaca;
        [Range(0f, 1f)] public float alfa = 0.35f;
        [Tooltip("Saat bola kebal, kaca berkedip (alfa bergantian).")]
        public float kedipKebalPerDetik = 10f;

        Renderer _renderer;
        Material _asli;
        MaterialPropertyBlock _blok;
        Color _warna = Color.white;

        void OnEnable() => RoundManager.RoundStarted += Terapkan;

        void OnDisable()
        {
            RoundManager.RoundStarted -= Terapkan;
            Pulihkan();
        }

        void Update()
        {
            if (_renderer == null) Terapkan();
            if (_renderer == null) return;

            // Kedip selama kebal (setelah kena pisau).
            float a = alfa;
            if (Level3Bola.Kebal && Mathf.Repeat(Time.time * kedipKebalPerDetik, 1f) < 0.5f) a = alfa * 0.25f;
            SetAlfa(a);
        }

        // Dipanggil saat bola ditemukan dan setiap ronde (RoundManager memasang ulang material bola tiap ronde).
        void Terapkan()
        {
            BallController bola = Level3Konteks.Bola;
            if (bola == null || materialKaca == null) return;
            _renderer = bola.GetComponent<Renderer>();
            if (_renderer == null) return;

            if (_renderer.sharedMaterial != materialKaca)
            {
                _asli = _renderer.sharedMaterial;
                _renderer.sharedMaterial = materialKaca;
            }

            if (_blok == null) _blok = new MaterialPropertyBlock();
            _renderer.GetPropertyBlock(_blok);
            _warna = !_blok.isEmpty ? _blok.GetColor(ColorId) : (_asli != null ? _asli.color : Color.white);
            SetAlfa(alfa);
        }

        void SetAlfa(float a)
        {
            if (_renderer == null) return;
            if (_blok == null) _blok = new MaterialPropertyBlock();
            _renderer.GetPropertyBlock(_blok);
            Color c = _warna;
            c.a = a;
            _blok.SetColor(ColorId, c);
            _renderer.SetPropertyBlock(_blok);
        }

        void Pulihkan()
        {
            if (_renderer == null) return;
            if (_asli != null) _renderer.sharedMaterial = _asli;
            if (_blok != null)
            {
                _renderer.GetPropertyBlock(_blok);
                Color c = _warna;
                c.a = 1f;
                _blok.SetColor(ColorId, c);
                _renderer.SetPropertyBlock(_blok);
            }
            _renderer = null;
            _asli = null;
        }
    }
}
