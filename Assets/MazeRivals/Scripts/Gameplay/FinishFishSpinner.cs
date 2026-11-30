using UnityEngine;

// Ikan finish: berputar terus pada sumbu Y, dengan sedikit naik turun. Dipasang di prefab Resources/FX/FinishFish;
// semua angka bisa diatur langsung di prefab. FinishFlag hanya menaruh ikan di tengah keset finish.
public class FinishFishSpinner : MonoBehaviour
{
    [Tooltip("Kecepatan putar sumbu Y (derajat per detik). Negatif = arah sebaliknya.")]
    public float spinDegreesPerSecond = 90f;
    [Tooltip("Tinggi ikan di atas keset (satuan dunia).")]
    public float hoverHeight = 0.6f;
    [Tooltip("Amplitudo naik turun. 0 = diam di tempat.")]
    public float bobAmount = 0.08f;
    public float bobSpeed = 2f;
    [Tooltip("Panjang ikan terpanjang di dunia. 0 = pakai ukuran prefab apa adanya.")]
    public float targetLength = 1.4f;

    Vector3 _baseLocal;
    float _yaw;
    Quaternion _baseRot;
    bool _ready;

    // Dipanggil FinishFlag setelah ikan menjadi anak papan: titik tengah keset (koordinat lokal papan).
    public void Place(Vector3 matCenterLocal)
    {
        var rs = GetComponentsInChildren<Renderer>();
        if (targetLength > 0f && rs.Length > 0)
        {
            Bounds bb = rs[0].bounds;
            foreach (var r in rs) bb.Encapsulate(r.bounds);
            float longest = Mathf.Max(bb.size.x, bb.size.y, bb.size.z, 0.01f);
            transform.localScale *= targetLength / longest;
        }
        Transform parent = transform.parent;
        float lift = parent != null ? hoverHeight / Mathf.Max(0.0001f, parent.lossyScale.y) : hoverHeight;
        _baseLocal = matCenterLocal + new Vector3(0f, lift, 0f);
        transform.localPosition = _baseLocal;
        _baseRot = transform.localRotation;
        _yaw = 0f;
        _ready = true;
    }

    void Update()
    {
        if (!_ready) return;
        float t = Time.unscaledTime;
        _yaw += spinDegreesPerSecond * Time.unscaledDeltaTime;
        transform.localRotation = Quaternion.Euler(0f, _yaw, 0f) * _baseRot;   // putar pada sumbu Y papan, orientasi prefab tetap
        transform.localPosition = _baseLocal + new Vector3(0f, Mathf.Sin(t * bobSpeed) * bobAmount, 0f);
    }
}
