using UnityEngine;

namespace Tamiauw.Level3
{
    // Penggiling adonan: sumbu sejajar X, hanya bergerak di Z mengikuti kemiringan meja, memantul pelan di batas,
    // dan lebih berat dari bola sehingga bisa menyapu bola. Badan berputar mengelilingi sumbu X saat menggelinding.
    [DefaultExecutionOrder(-40)]
    public class PenggilingAdonan : BendaDinamis2D
    {
        public Transform badan;
        public float panjangTotal = 3.3f;
        public float radius = 0.32f;
        public float drag = 0.4f;
        [Tooltip("Batas gerak Z (min, max).")]
        public Vector2 batasZ = new Vector2(-5.82f, 1.65f);
        [Range(0f, 1f)] public float pantulanBatas = 0.3f;

        float _sudut;
        float _zSebelum;

        protected override void Awake()
        {
            base.Awake();
            _zSebelum = PosisiAwal.y;
        }

        protected override void BuatCollider(GameObject go, PhysicsMaterial2D mat)
        {
            var c = go.AddComponent<CapsuleCollider2D>();
            c.direction = CapsuleDirection2D.Horizontal;
            c.size = new Vector2(panjangTotal, radius * 2f);
            c.sharedMaterial = mat;
            Body.constraints = RigidbodyConstraints2D.FreezePositionX | RigidbodyConstraints2D.FreezeRotation;
            Body.drag = drag;
        }

        protected override void ResetRonde()
        {
            base.ResetRonde();
            _sudut = 0f;
            _zSebelum = PosisiAwal.y;
        }

        void FixedUpdate()
        {
            if (!Siap()) return;

            Body.AddForce(new Vector2(0f, Level3Konteks.GravitasiBidang().y) * Body.mass);

            Vector2 p = Body.position;
            Vector2 v = Body.velocity;
            if (p.y < batasZ.x)
            {
                Body.position = new Vector2(p.x, batasZ.x);
                if (v.y < 0f) Body.velocity = new Vector2(v.x, -v.y * pantulanBatas);
            }
            else if (p.y > batasZ.y)
            {
                Body.position = new Vector2(p.x, batasZ.y);
                if (v.y > 0f) Body.velocity = new Vector2(v.x, -v.y * pantulanBatas);
            }
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (badan == null || Body == null) return;
            float z = transform.localPosition.z;
            _sudut += (z - _zSebelum) / Mathf.Max(0.01f, radius) * Mathf.Rad2Deg;
            _zSebelum = z;
            badan.localRotation = Quaternion.Euler(_sudut, 0f, 0f);
        }
    }
}
