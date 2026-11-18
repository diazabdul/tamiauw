using UnityEngine;

namespace Tamiauw.Level3
{
    // Dasar benda yang bergerak di dunia 2D papan (kaleng, penggiling). Body dibuat sebagai anak
    // Plane2DWorld saat level dimuat (ikut terhapus bersama level); visual (objek ini, anak MejaPivot)
    // disalin dari posisi body tiap frame sehingga selalu menempel di permukaan papan.
    public abstract class BendaDinamis2D : MonoBehaviour
    {
        public float massa = 1.5f;
        [Range(0f, 1f)] public float pantulan = 0.8f;

        protected Rigidbody2D Body { get; private set; }
        protected Vector2 PosisiAwal { get; private set; }

        Plane2DWorld _dunia;

        protected virtual void Awake() => PosisiAwal = new Vector2(transform.localPosition.x, transform.localPosition.z);

        protected virtual void OnEnable() => RoundManager.RoundStarted += ResetRonde;
        protected virtual void OnDisable() => RoundManager.RoundStarted -= ResetRonde;

        protected abstract void BuatCollider(GameObject go, PhysicsMaterial2D mat);

        protected bool Siap()
        {
            Plane2DWorld dunia = Level3Konteks.Dunia;
            if (dunia == null) return false;
            if (dunia == _dunia && Body != null) return true;

            _dunia = dunia;
            var go = new GameObject("Benda_" + name);
            go.transform.SetParent(dunia.transform, false);
            go.transform.localPosition = new Vector3(PosisiAwal.x, PosisiAwal.y, 0f);

            Body = go.AddComponent<Rigidbody2D>();
            Body.gravityScale = 0f;
            Body.mass = massa;
            Body.freezeRotation = true;
            Body.interpolation = RigidbodyInterpolation2D.Interpolate;
            Body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            Body.sleepMode = RigidbodySleepMode2D.NeverSleep;

            var mat = new PhysicsMaterial2D("Benda_" + name) { friction = 0f, bounciness = pantulan };
            BuatCollider(go, mat);
            // Benturan bola memakai suara pagar yang sudah ada.
            go.AddComponent<Wall2D>().Init(dunia);
            return true;
        }

        protected virtual void ResetRonde()
        {
            if (Body == null) return;
            Body.position = PosisiAwal;
            Body.velocity = Vector2.zero;
            Body.transform.localPosition = new Vector3(PosisiAwal.x, PosisiAwal.y, 0f);
        }

        protected virtual void LateUpdate()
        {
            if (Body == null) return;
            Vector2 p = Body.transform.localPosition;
            transform.localPosition = new Vector3(p.x, transform.localPosition.y, p.y);
        }
    }
}
