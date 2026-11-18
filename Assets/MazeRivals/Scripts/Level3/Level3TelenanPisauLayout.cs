using System;
using UnityEngine;

namespace Tamiauw.Level3
{
    public enum JenisPagar { Mentimun, PisauDapur, Wortel }

    // Satu potong pagar sayur/pisau. Sejajar sumbu X, di garis Z tertentu.
    [Serializable]
    public class PagarItem
    {
        public string nama;
        public JenisPagar jenis;
        [Tooltip("Garis tengah pagar (Z lokal MejaPivot).")]
        public float z;
        public float xMin;
        public float xMax;

        public PagarItem(string nama, JenisPagar jenis, float z, float xMin, float xMax)
        {
            this.nama = nama;
            this.jenis = jenis;
            this.z = z;
            this.xMin = xMin;
            this.xMax = xMax;
        }
    }

    // Genangan berbentuk elips di permukaan papan.
    [Serializable]
    public class GenanganItem
    {
        public string nama;
        public Vector2 pusat;
        public float rx;
        public float rz;
        public Color warna;

        public GenanganItem(string nama, Vector2 pusat, float rx, float rz, Color warna)
        {
            this.nama = nama;
            this.pusat = pusat;
            this.rx = rx;
            this.rz = rz;
            this.warna = warna;
        }
    }

    // Semua koordinat Level 3 "Telenan Pisau". Lokal terhadap MejaPivot; Vector2 = (x, z); Y = 0 permukaan papan.
    [CreateAssetMenu(fileName = "Level3TelenanPisauLayout", menuName = "Maze Rivals/Level 3 Layout (Telenan Pisau)")]
    public class Level3TelenanPisauLayout : ScriptableObject
    {
        [Header("Papan")]
        [Tooltip("Ukuran papan utama (X, Z), berpusat di (0, 0).")]
        public Vector2 ukuranPapan = new Vector2(24f, 12.9f);
        public float radiusSudutPapan = 0.9f;
        public float tebalPapan = 0.6f;
        [Tooltip("Tekstur kayu. Kosong = warna polos di bawah.")]
        public Texture2D teksturPapan;
        public Color warnaPapan = new Color32(0xDB, 0xA4, 0x68, 0xFF);

        [Header("Gagang (menyatu dengan papan di sisi +X)")]
        public Vector2 gagangMin = new Vector2(11f, -1.4f);
        public Vector2 gagangMax = new Vector2(14.3f, 1.4f);
        public float radiusSudutGagang = 0.9f;
        public Vector2 lubangGantungan = new Vector2(13.1f, 0f);
        public float radiusLubangGantungan = 0.7f;

        [Header("Bibir tepi")]
        public float tinggiBibir = 0.24f;
        public float lebarBibir = 0.22f;
        [Tooltip("Setengah ukuran garis tengah bibir (X, Z).")]
        public Vector2 setengahBibir = new Vector2(11.8f, 6.25f);
        public float radiusSudutBibir = 0.75f;
        [Tooltip("Bukaan tepi terbuka di sisi Z = +setengahBibir.y: rentang X (min, max).")]
        public Vector2 bukaanTepiX = new Vector2(-6f, 3.43f);
        [Tooltip("Bukaan ke gagang di sisi X = +setengahBibir.x: rentang Z (min, max).")]
        public Vector2 bukaanGagangZ = new Vector2(-1.4f, 1.4f);
        public Color warnaBibir = new Color32(0xC0, 0x86, 0x4E, 0xFF);

        [Header("Lubang remah")]
        public Vector2[] lubangRemah =
        {
            new Vector2(4.72f, -3.65f),
            new Vector2(0.43f, -4.93f),
            new Vector2(-3.43f, -3.43f),
        };
        public float radiusLubangRemah = 0.7f;

        [Header("Pagar sayur & pisau")]
        public float tinggiPenghalangPagar = 0.6f;
        public PagarItem[] pagar =
        {
            new PagarItem("A_Mentimun", JenisPagar.Mentimun, -2.14f, 2.75f, 8.15f),
            new PagarItem("A_Pisau", JenisPagar.PisauDapur, -2.14f, -4.12f, 1.33f),
            new PagarItem("A_Wortel", JenisPagar.Wortel, -2.14f, -11.7f, -5.53f),
            new PagarItem("B_Pisau", JenisPagar.PisauDapur, 2.14f, 5.96f, 11.7f),
            new PagarItem("B_Wortel", JenisPagar.Wortel, 2.14f, -0.90f, 4.55f),
            new PagarItem("B_Mentimun", JenisPagar.Mentimun, 2.14f, -7.72f, -2.32f),
        };
        public float radiusMentimun = 0.3f;
        public Color warnaMentimun = new Color32(0x3F, 0x7F, 0x2F, 0xFF);
        public float radiusWortelUjung = 0.12f;
        public float radiusWortelPangkal = 0.3f;
        public Color warnaWortel = new Color32(0xEE, 0x7D, 0x2E, 0xFF);
        public float tinggiBilahPisauDapur = 0.5f;
        public float tebalBilahPisauDapur = 0.07f;
        public float panjangGagangPisauDapur = 1.3f;

        [Header("Start")]
        public Vector2 start = new Vector2(10.7f, 4.5f);
        public float radiusStart = 0.85f;

        [Header("Finish")]
        public Vector2 finish = new Vector2(-10.08f, -4.29f);
        public float radiusPiring = 1f;
        [Tooltip("Sisi kotak trigger finish. Bola finish saat pusatnya dalam (sisi/2 + radius bola) dari pusat.")]
        public float sisiTriggerFinish = 0.9f;
        public float radiusDalamCincin = 1.15f;
        public float radiusLuarCincin = 1.32f;
        public Color warnaCincin = new Color(1f, 0.42f, 0.72f);
        public Vector3 posisiSachet = new Vector3(-10.5f, 0.82f, -5.75f);

        [Header("Bantalan cepat")]
        public Vector2 pusatBantalan = new Vector2(6.86f, 4.25f);
        public Vector2 ukuranBantalan = new Vector2(1.9f, 2.1f);

        [Header("Pisau cacah")]
        public float[] xPisauCacah = { 1.72f, -4.29f };
        public float zPisauCacah = 4.25f;
        [Tooltip("Ukuran bilah (X tebal, Y tinggi, Z panjang).")]
        public Vector3 ukuranBilahCacah = new Vector3(0.08f, 2f, 3.7f);
        [Tooltip("Y sisi bawah bilah saat diam di atas.")]
        public float yBawahBilahAtas = 2.6f;
        public Vector2 ukuranDecalPeringatan = new Vector2(1.7f, 3.7f);

        [Header("Genangan")]
        public GenanganItem kecap = new GenanganItem("Kecap", new Vector2(1.72f, 1.16f), 1.5f, 0.72f, new Color(0.24f, 0.11f, 0.05f));
        public GenanganItem minyak = new GenanganItem("Minyak", new Vector2(-4.29f, -0.94f), 1.7f, 0.78f, new Color(0.96f, 0.82f, 0.35f));

        [Header("Telur")]
        public Vector2 telur = new Vector2(-10.2f, 3.4f);
        public float radiusTelur = 0.32f;
        public Vector2 radiusKuningTelur = new Vector2(1.1f, 0.9f);

        [Header("Kaleng tuna")]
        public Vector2[] kaleng =
        {
            new Vector2(-0.86f, -0.60f),
            new Vector2(4.29f, 1.29f),
            new Vector2(-7.29f, 1.29f),
        };
        public float radiusKaleng = 0.45f;
        public float tinggiKaleng = 0.5f;

        [Header("Penggiling adonan")]
        public float xPenggiling = 10f;
        public float zAwalPenggiling = -0.5f;
        public Vector2 batasZPenggiling = new Vector2(-5.82f, 1.65f);
        public float panjangBadanPenggiling = 2.2f;
        public float radiusPenggiling = 0.32f;
        public float panjangGagangPenggiling = 0.55f;

        // ============================================================
        // Mekanik (Tahap 2). Dibaca builder saat memasang komponen; ubah di sini lalu bangun ulang.
        // ============================================================

        [Header("Mekanik: genangan")]
        [Tooltip("Pengali drag bola di kecap (lengket).")]
        public float kecapPengaliDrag = 3f;
        [Range(0f, 1f)] public float kecapKontrol = 0.75f;
        [Tooltip("Pengali drag bola di minyak / kuning telur (licin).")]
        public float minyakPengaliDrag = 0.05f;
        [Range(0f, 1f)] public float minyakKontrol = 0.28f;

        [Header("Mekanik: bantalan cepat")]
        public float bantalanKecepatanMin = 8.5f;

        [Header("Mekanik: pisau cacah")]
        public float pisauPeriode = 3.2f;
        [Tooltip("Selisih waktu antar pisau (detik).")]
        public float pisauSelisih = 1.6f;

        [Header("Mekanik: kaleng")]
        public float kalengMassa = 1.5f;
        [Tooltip("Seberapa kuat bola dipantulkan kaleng (0..1).")]
        [Range(0f, 1f)] public float kalengPantulan = 0.8f;
        public float kalengSudutMinGeser = 8f;

        [Header("Mekanik: penggiling")]
        public float penggilingMassa = 4f;

        [Header("Miauw di dalam bola")]
        [Tooltip("Skala model Miauw. 1 = ukuran asli (dirancang pas di bola berdiameter 1).")]
        public float skalaMiauw = 1f;
        [Tooltip("Koreksi arah hadap (derajat Y) bila wajah Miauw tidak menghadap kamera.")]
        public float yawMiauw = 0f;

        // ============================================================
        // Bentuk papan (dipakai builder dan BatasPapanTelenan)
        // ============================================================

        public Vector2 PapanMin => -ukuranPapan * 0.5f;
        public Vector2 PapanMax => ukuranPapan * 0.5f;

        // Kotak pembatas papan + gagang (untuk TableSurface).
        public Vector2 BatasMin => Vector2.Min(PapanMin, gagangMin);
        public Vector2 BatasMax => Vector2.Max(PapanMax, gagangMax);

        // True kalau titik (x, z) berada di atas papan atau gagang.
        public bool DiAtasPapan(Vector2 p)
        {
            return DalamPersegiBulat(p, PapanMin, PapanMax, radiusSudutPapan)
                || DalamPersegiBulat(p, gagangMin, gagangMax, radiusSudutGagang);
        }

        // Titik di papan/gagang yang paling dekat ke p (p sendiri kalau sudah di atas papan).
        public Vector2 TitikTerdekatDiPapan(Vector2 p)
        {
            Vector2 a = TerdekatPersegiBulat(p, PapanMin, PapanMax, radiusSudutPapan);
            Vector2 b = TerdekatPersegiBulat(p, gagangMin, gagangMax, radiusSudutGagang);
            return (a - p).sqrMagnitude <= (b - p).sqrMagnitude ? a : b;
        }

        // Semua lubang tembus (remah + gantungan): pusat dan radius.
        public bool CariLubang(Vector2 p, float toleransi, out Vector2 pusat, out float radius)
        {
            for (int i = 0; i < lubangRemah.Length; i++)
            {
                if ((p - lubangRemah[i]).magnitude <= radiusLubangRemah + toleransi)
                {
                    pusat = lubangRemah[i];
                    radius = radiusLubangRemah;
                    return true;
                }
            }
            if ((p - lubangGantungan).magnitude <= radiusLubangGantungan + toleransi)
            {
                pusat = lubangGantungan;
                radius = radiusLubangGantungan;
                return true;
            }
            pusat = Vector2.zero;
            radius = 0f;
            return false;
        }

        static Vector2 TerdekatPersegiBulat(Vector2 p, Vector2 min, Vector2 max, float r)
        {
            r = Mathf.Min(r, (max.x - min.x) * 0.5f, (max.y - min.y) * 0.5f);
            Vector2 q = new Vector2(Mathf.Clamp(p.x, min.x + r, max.x - r), Mathf.Clamp(p.y, min.y + r, max.y - r));
            Vector2 d = p - q;
            return d.magnitude <= r ? p : q + d.normalized * r;
        }

        public static bool DalamPersegiBulat(Vector2 p, Vector2 min, Vector2 max, float r)
        {
            if (p.x < min.x || p.x > max.x || p.y < min.y || p.y > max.y) return false;
            r = Mathf.Min(r, (max.x - min.x) * 0.5f, (max.y - min.y) * 0.5f);
            float cx = Mathf.Clamp(p.x, min.x + r, max.x - r);
            float cy = Mathf.Clamp(p.y, min.y + r, max.y - r);
            return (p - new Vector2(cx, cy)).sqrMagnitude <= r * r;
        }
    }
}
