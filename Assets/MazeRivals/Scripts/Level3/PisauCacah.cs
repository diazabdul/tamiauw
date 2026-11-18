using UnityEngine;
using UnityEngine.Events;

namespace Tamiauw.Level3
{
    // Pisau cacah: naik-turun berulang. Saat di bawah, bilah jadi dinding di dunia 2D.
    // Hanya mematikan di akhir fase jatuh dan selama diam di bawah.
    // Waktu siklus dihitung dari awal ronde, jadi kedua pisau selalu berselang-seling dengan offset tetap.
    [DefaultExecutionOrder(-40)]
    public class PisauCacah : MonoBehaviour
    {
        [Header("Referensi")]
        public Transform bilah;
        public GameObject peringatan;

        [Header("Siklus (detik)")]
        public float periode = 3.2f;
        public float offset = 0f;
        public float akhirDiam = 1.7f;
        public float akhirAncang = 2.4f;
        public float akhirJatuh = 2.52f;
        public float akhirBawah = 2.9f;

        [Header("Gerak bilah (Y sisi bawah, lokal papan)")]
        public float yAtas = 2.6f;
        public float naikAncang = 0.35f;

        [Header("Ukuran di bidang papan")]
        [Tooltip("Tebal (x) dan panjang (z) bilah.")]
        public Vector2 ukuranBilah = new Vector2(0.08f, 3.7f);
        [Tooltip("Tebal dinding 2D saat bilah di bawah (lebih tebal dari bilah agar bola tidak tembus).")]
        public float tebalDinding = 0.3f;
        [Tooltip("Bagian akhir fase jatuh yang sudah mematikan (0..1).")]
        [Range(0f, 1f)] public float mulaiMematikan = 0.5f;

        [Header("Peringatan")]
        public float kedipPerDetik = 8f;

        [Header("Event")]
        [Tooltip("Dipanggil saat bilah menyentuh papan (hubungkan ke MMF_Player getar papan).")]
        public UnityEvent onHantam = new UnityEvent();

        float _mulai;
        bool _diBawahSebelumnya;
        Plane2DWorld _duniaDinding;
        BoxCollider2D _dinding;
        Vector2 _pusat;
        bool _pusatSiap;

        float Fase => Mathf.Repeat(Time.time - _mulai + offset, periode);

        void OnEnable() => RoundManager.RoundStarted += MulaiSiklus;
        void OnDisable() => RoundManager.RoundStarted -= MulaiSiklus;
        void Start() => MulaiSiklus();

        void MulaiSiklus()
        {
            _mulai = Time.time;
            _diBawahSebelumnya = false;
        }

        Vector2 Pusat
        {
            get
            {
                if (!_pusatSiap)
                {
                    _pusat = new Vector2(transform.localPosition.x, transform.localPosition.z);
                    _pusatSiap = true;
                }
                return _pusat;
            }
        }

        // Y sisi bawah bilah pada waktu t dalam siklus.
        float YBawah(float t)
        {
            if (t < akhirDiam) return yAtas;
            if (t < akhirAncang)
                return yAtas + naikAncang * Mathf.SmoothStep(0f, 1f, (t - akhirDiam) / (akhirAncang - akhirDiam));
            if (t < akhirJatuh)
            {
                float k = (t - akhirAncang) / (akhirJatuh - akhirAncang);
                return Mathf.Lerp(yAtas + naikAncang, 0f, k * k);
            }
            if (t < akhirBawah) return 0f;
            return Mathf.Lerp(0f, yAtas, Mathf.SmoothStep(0f, 1f, (t - akhirBawah) / (periode - akhirBawah)));
        }

        bool Mematikan(float t) => t >= akhirAncang + (akhirJatuh - akhirAncang) * mulaiMematikan && t < akhirBawah;
        bool DiBawah(float t) => t >= akhirJatuh && t < akhirBawah;

        void Update()
        {
            float t = Fase;
            if (bilah != null) bilah.localPosition = new Vector3(0f, YBawah(t), 0f);

            if (peringatan != null)
            {
                bool waspada = t >= akhirDiam && t < akhirJatuh;
                peringatan.SetActive(waspada && Mathf.Repeat(Time.time * kedipPerDetik, 1f) < 0.5f);
            }

            bool bawah = DiBawah(t);
            if (bawah && !_diBawahSebelumnya)
            {
                onHantam?.Invoke();
                Level3Events.RaisePisauMenghantam();
                Sfx.Play(SfxId.TableTrap, 0.8f);
            }
            _diBawahSebelumnya = bawah;
        }

        void FixedUpdate()
        {
            float t = Fase;
            SiapkanDinding();
            if (_dinding != null) _dinding.enabled = DiBawah(t);

            if (!Mematikan(t) || !Level3Konteks.BolaDiMeja(out Rigidbody2D body)) return;

            Vector2 d = body.position - Pusat;
            float r = Level3Konteks.RadiusBola;
            float setengahTebal = Mathf.Max(ukuranBilah.x, tebalDinding) * 0.5f;
            if (Mathf.Abs(d.x) <= setengahTebal + r + 0.02f && Mathf.Abs(d.y) <= ukuranBilah.y * 0.5f + r)
                Level3Bola.KenaPisau(Pusat);
        }

        // Dinding 2D dibuat sebagai anak Plane2DWorld (ikut terhapus bersama level).
        void SiapkanDinding()
        {
            Plane2DWorld dunia = Level3Konteks.Dunia;
            if (dunia == null || dunia == _duniaDinding) return;

            _duniaDinding = dunia;
            var go = new GameObject("Dinding_" + name);
            go.transform.SetParent(dunia.transform, false);
            go.transform.localPosition = new Vector3(Pusat.x, Pusat.y, 0f);
            _dinding = go.AddComponent<BoxCollider2D>();
            _dinding.size = new Vector2(tebalDinding, ukuranBilah.y);
            _dinding.enabled = false;
            go.AddComponent<Wall2D>().Init(dunia);
        }
    }
}
