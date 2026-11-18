using Tamiauw.Level3;
using UnityEngine;

namespace Tamiauw.Reaksi
{
    // Miauw di dalam bola: mengikuti posisi bola, selalu tegak dan menghadap kamera, serta mengganti mata
    // sesuai kejadian. Kena pisau = mata panik MELEBAR sesaat; nyawa terakhir habis = mata panik besar
    // sampai ronde berakhir; jatuh = panik; finish = senang; selain itu normal dengan kedip sesekali.
    public class MiauwEkspresi : MonoBehaviour
    {
        enum Ekspresi { Normal, Senang, Panik }

        [Header("Mata (anak dari model Miauw)")]
        public Transform mataNormal;
        public Transform mataSenang;
        public Transform mataPanik;
        [Tooltip("Objek yang disembunyikan saat bola tidak aktif (biasanya model Miauw).")]
        public GameObject model;

        [Header("Kena pisau: mata melebar")]
        public float skalaPuncak = 1.7f;
        public float skalaTahan = 1.35f;
        public float durasiPop = 0.1f;
        public float durasiPanik = 0.6f;

        [Header("Nyawa terakhir habis")]
        public float skalaHabis = 2.3f;
        [Tooltip("Mata sedikit dilebarkan ke samping saat sangat besar agar tidak saling menutupi.")]
        public float lebarTambahanHabis = 0.15f;

        [Header("Kedip")]
        public float jedaKedip = 3f;
        public float lamaKedip = 0.12f;

        [Header("Ikuti bola")]
        public Vector3 offset = Vector3.zero;
        [Tooltip("Koreksi arah hadap model (derajat Y) bila wajah tidak menghadap kamera.")]
        public float koreksiYaw = 0f;

        Vector3 _skalaNormal, _skalaSenang, _skalaPanik;
        float _panikSampai;
        float _popMulai = -99f;
        bool _habis;
        bool _senang;
        float _kedipBerikut;
        Transform _kamera;

        void Awake()
        {
            if (mataNormal != null) _skalaNormal = mataNormal.localScale;
            if (mataSenang != null) _skalaSenang = mataSenang.localScale;
            if (mataPanik != null)
            {
                _skalaPanik = mataPanik.localScale;
            }
            _kedipBerikut = Time.unscaledTime + jedaKedip;
        }

        void OnEnable()
        {
            Level3Events.KenaPisau += SaatKenaPisau;
            RoundManager.RoundStarted += ResetRonde;
            FinishZone finish = FindObjectOfType<FinishZone>();
            if (finish != null) finish.onBallFinish.AddListener(SaatFinish);
        }

        void OnDisable()
        {
            Level3Events.KenaPisau -= SaatKenaPisau;
            RoundManager.RoundStarted -= ResetRonde;
            FinishZone finish = FindObjectOfType<FinishZone>();
            if (finish != null) finish.onBallFinish.RemoveListener(SaatFinish);
        }

        void ResetRonde()
        {
            _habis = false;
            _senang = false;
            _panikSampai = 0f;
        }

        void SaatKenaPisau(Vector3 posisi, bool nyawaHabis)
        {
            _popMulai = Time.unscaledTime;
            _panikSampai = Time.unscaledTime + durasiPanik;
            if (nyawaHabis) _habis = true;
        }

        void SaatFinish() => _senang = true;

        void LateUpdate()
        {
            BallController bola = Level3Konteks.Bola;
            bool tampil = bola != null && bola.gameObject.activeInHierarchy && bola.State != BallState.Unbound;
            if (model != null && model.activeSelf != tampil) model.SetActive(tampil);
            if (!tampil) return;

            // Ikuti posisi bola, tegak, wajah ke kamera (hanya diputar di sumbu Y).
            transform.position = bola.transform.position + offset;
            if (_kamera == null && Camera.main != null) _kamera = Camera.main.transform;
            if (_kamera != null)
            {
                Vector3 arah = _kamera.position - transform.position;
                arah.y = 0f;
                if (arah.sqrMagnitude > 1e-4f)
                    transform.rotation = Quaternion.LookRotation(arah) * Quaternion.Euler(0f, koreksiYaw, 0f);
            }

            RoundManager ronde = Level3Konteks.Ronde;
            if (ronde != null && ronde.LivesRemaining <= 0 && !_senang) _habis = true;

            Ekspresi e = Ekspresi.Normal;
            if (_senang) e = Ekspresi.Senang;
            else if (_habis || Time.unscaledTime < _panikSampai || bola.State == BallState.Falling) e = Ekspresi.Panik;

            Atur(mataNormal, e == Ekspresi.Normal);
            Atur(mataSenang, e == Ekspresi.Senang);
            Atur(mataPanik, e == Ekspresi.Panik);

            if (mataPanik != null)
            {
                // Saat nyawa habis, mata juga dilebarkan sedikit ke samping (sumbu X lokal model).
                float s = SkalaPanik();
                float lebar = _habis ? 1f + lebarTambahanHabis : 1f;
                mataPanik.localScale = new Vector3(_skalaPanik.x * s * lebar, _skalaPanik.y * s, _skalaPanik.z * s);
            }

            if (mataNormal != null) mataNormal.localScale = new Vector3(_skalaNormal.x, _skalaNormal.y * Kedip(), _skalaNormal.z);
            if (mataSenang != null) mataSenang.localScale = _skalaSenang;
        }

        float SkalaPanik()
        {
            if (_habis) return skalaHabis;
            float t = Time.unscaledTime - _popMulai;
            if (t < 0f || Time.unscaledTime >= _panikSampai) return 1f;
            if (t < durasiPop) return Mathf.Lerp(1f, skalaPuncak, t / durasiPop);
            float sisa = Mathf.Clamp01((t - durasiPop) / Mathf.Max(0.01f, durasiPanik - durasiPop));
            return Mathf.Lerp(skalaPuncak, skalaTahan, Mathf.SmoothStep(0f, 1f, sisa));
        }

        float Kedip()
        {
            float now = Time.unscaledTime;
            if (now >= _kedipBerikut + lamaKedip) _kedipBerikut = now + jedaKedip * Random.Range(0.7f, 1.3f);
            return now >= _kedipBerikut && now < _kedipBerikut + lamaKedip ? 0.1f : 1f;
        }

        static void Atur(Transform t, bool aktif)
        {
            if (t != null && t.gameObject.activeSelf != aktif) t.gameObject.SetActive(aktif);
        }
    }
}
