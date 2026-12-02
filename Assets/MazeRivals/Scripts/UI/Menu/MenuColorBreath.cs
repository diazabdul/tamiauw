using UnityEngine;
using UnityEngine.UI;

// Menaikkan dan menurunkan transparansi lapisan warna (mis. gradasi pink di atas gradasi oranye) secara pelan,
// sehingga warna background terasa "bernapas". Pasang di Image lapisan pink. Memakai waktu tanpa skala.
[RequireComponent(typeof(Image))]
public class MenuColorBreath : MonoBehaviour
{
    [Tooltip("Lama satu siklus penuh (detik).")]
    [SerializeField] float period = 12f;
    [SerializeField, Range(0f, 1f)] float minAlpha = 0f;
    [SerializeField, Range(0f, 1f)] float maxAlpha = 0.6f;

    Image _image;

    void Awake() => _image = GetComponent<Image>();

    void Update()
    {
        float k = 0.5f - 0.5f * Mathf.Cos(Time.unscaledTime * Mathf.PI * 2f / Mathf.Max(0.1f, period));
        var c = _image.color;
        c.a = Mathf.Lerp(minAlpha, maxAlpha, k);
        _image.color = c;
    }
}
