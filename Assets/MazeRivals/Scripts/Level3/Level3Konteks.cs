using System;
using UnityEngine;

namespace Tamiauw.Level3
{
    // Referensi runtime bersama untuk mekanik Level 3. Objek-objek ini ada di Bootstrapper atau dibuat
    // RoundManager saat level dimuat, jadi dicari secara lazy dan dicari ulang kalau sudah hancur.
    public static class Level3Konteks
    {
        static BallController _bola;
        static Plane2DWorld _dunia;
        static RoundManager _ronde;
        static TableController _meja;
        static TableSurface _permukaan;

        public static BallController Bola => _bola != null ? _bola : (_bola = UnityEngine.Object.FindObjectOfType<BallController>());
        public static Plane2DWorld Dunia => _dunia != null ? _dunia : (_dunia = UnityEngine.Object.FindObjectOfType<Plane2DWorld>());
        public static RoundManager Ronde => _ronde != null ? _ronde : (_ronde = UnityEngine.Object.FindObjectOfType<RoundManager>());
        public static TableController Meja => _meja != null ? _meja : (_meja = UnityEngine.Object.FindObjectOfType<TableController>());
        public static TableSurface Permukaan => _permukaan != null ? _permukaan : (_permukaan = UnityEngine.Object.FindObjectOfType<TableSurface>());
        public static GameConfig Config => GameSceneLoader.Instance != null ? GameSceneLoader.Instance.Config : null;

        public static float RadiusBola => Bola != null ? Bola.Radius : 0.5f;

        // True kalau bola sedang menggelinding di atas papan (simulasi 2D aktif).
        public static bool BolaDiMeja(out Rigidbody2D body)
        {
            body = null;
            BallController b = Bola;
            Plane2DWorld w = Dunia;
            if (b == null || w == null || w.Body == null || b.State != BallState.OnTable) return false;
            body = w.Body;
            return true;
        }

        // Gravitasi sejajar bidang papan (koordinat plane), sama seperti yang dipakai BallController.
        public static Vector2 GravitasiBidang()
        {
            TableController meja = Meja;
            Quaternion rot = meja != null ? meja.LogicalRotation : Quaternion.identity;
            Vector3 g = Quaternion.Inverse(rot) * Physics.gravity;
            float skala = Config != null ? Config.planeGravityScale : 1f;
            return new Vector2(g.x, g.z) * skala;
        }

        // Sudut miring papan terhadap bidang datar (derajat).
        public static float SudutMiring()
        {
            TableController meja = Meja;
            Quaternion rot = meja != null ? meja.LogicalRotation : Quaternion.identity;
            return Vector3.Angle(rot * Vector3.up, Vector3.up);
        }

        // Posisi plane (x, z lokal MejaPivot) dari sebuah titik dunia.
        public static Vector2 KePlane(Vector3 dunia)
        {
            TableSurface s = Permukaan;
            return s != null ? s.WorldToPlane(dunia) : new Vector2(dunia.x, dunia.z);
        }
    }

    // Bus event Level 3 (pola sama dengan TableEvents). Didengar komponen reaksi dan efek Feel.
    public static class Level3Events
    {
        // posisi dunia bola, apakah nyawa habis karena pukulan ini
        public static event Action<Vector3, bool> KenaPisau;
        public static event Action PisauMenghantam;

        public static void RaiseKenaPisau(Vector3 posisi, bool nyawaHabis) => KenaPisau?.Invoke(posisi, nyawaHabis);
        public static void RaisePisauMenghantam() => PisauMenghantam?.Invoke();
    }
}
