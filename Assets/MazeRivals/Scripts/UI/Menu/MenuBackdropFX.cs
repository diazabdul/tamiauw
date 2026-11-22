using UnityEngine;
using UnityEngine.UI;

// Menggeser tekstur kotak-kotak di belakang menu secara pelan dan tanpa putus. Pasang di RawImage "Checker".
// Memakai waktu tanpa skala, jadi tetap bergerak saat game dijeda.
[RequireComponent(typeof(RawImage))]
public class MenuBackdropFX : MonoBehaviour
{
    [Tooltip("Kecepatan geser dalam kotak (2x2 sel) per detik. Negatif = arah sebaliknya.")]
    [SerializeField] Vector2 speed = new Vector2(0.025f, -0.018f);

    RawImage _image;
    Vector2 _offset;

    void Awake() => _image = GetComponent<RawImage>();

    void Update()
    {
        _offset += speed * Time.unscaledDeltaTime;
        _offset.x -= Mathf.Floor(_offset.x);
        _offset.y -= Mathf.Floor(_offset.y);
        var r = _image.uvRect;
        r.x = _offset.x;
        r.y = _offset.y;
        _image.uvRect = r;
    }
}
