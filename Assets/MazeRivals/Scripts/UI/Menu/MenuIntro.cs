using UnityEngine;
using UnityEngine.EventSystems;

// Animasi layar Home: judul turun dengan efek pantul, tombol muncul berurutan, lalu judul "bernapas"
// dan tombol yang terpilih berdenyut pelan. Dimainkan tiap kali layar dibuka. Memakai waktu tanpa skala.
public class MenuIntro : MonoBehaviour
{
    [Header("Referensi")]
    [Tooltip("Kosongkan untuk memakai anak aktif bernama \"Title\".")]
    [SerializeField] RectTransform title;
    [SerializeField] RectTransform buttonsRoot;   // anak-anaknya adalah tombol

    [Header("Masuk")]
    [SerializeField] float titleDrop = 420f;
    [SerializeField] float titleTime = 0.75f;
    [SerializeField] float buttonDelay = 0.35f;
    [SerializeField] float buttonStagger = 0.09f;
    [SerializeField] float buttonTime = 0.45f;

    [Header("Setelah masuk")]
    [SerializeField] float breatheScale = 0.025f;
    [SerializeField] float breatheSpeed = 1.4f;
    [SerializeField] float bobAmount = 8f;
    [SerializeField] float selectedScale = 0.045f;
    [SerializeField] float selectedSpeed = 3.2f;

    float _start;
    Vector2 _titlePos;
    Vector3 _titleScale;
    RectTransform _resolvedTitle;

    void OnEnable()
    {
        _start = Time.unscaledTime;
        _resolvedTitle = ResolveTitle();
        if (_resolvedTitle != null)
        {
            _titlePos = _resolvedTitle.anchoredPosition;
            _titleScale = _resolvedTitle.localScale;
        }
        Apply();
    }

    void OnDisable()
    {
        if (_resolvedTitle != null)
        {
            _resolvedTitle.anchoredPosition = _titlePos;
            _resolvedTitle.localScale = _titleScale;
        }
        if (buttonsRoot != null)
            foreach (Transform c in buttonsRoot) c.localScale = Vector3.one;
    }

    RectTransform ResolveTitle()
    {
        if (title != null && title.gameObject.activeInHierarchy) return title;
        foreach (Transform c in transform)
            if (c.name == "Title" && c.gameObject.activeInHierarchy) return (RectTransform)c;
        return title;
    }

    void Update() => Apply();

    void Apply()
    {
        float t = Time.unscaledTime - _start;

        if (_resolvedTitle != null)
        {
            float p = Mathf.Clamp01(t / titleTime);
            float drop = titleDrop * (1f - EaseOutBack(p));
            float live = Mathf.Max(0f, t - titleTime);
            float breathe = 1f + Mathf.Sin(live * breatheSpeed) * breatheScale * Mathf.Clamp01(live);
            float bob = Mathf.Sin(live * breatheSpeed * 0.6f) * bobAmount * Mathf.Clamp01(live);
            _resolvedTitle.anchoredPosition = _titlePos + new Vector2(0f, drop + bob);
            _resolvedTitle.localScale = _titleScale * breathe;
        }

        if (buttonsRoot == null) return;
        GameObject selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
        int shown = 0;
        foreach (Transform c in buttonsRoot)
        {
            if (!c.gameObject.activeSelf) continue;
            float p = Mathf.Clamp01((t - buttonDelay - shown * buttonStagger) / buttonTime);
            shown++;
            float s = EaseOutBack(p);
            if (p >= 1f && c.gameObject == selected)
                s = 1f + selectedScale * (0.5f + 0.5f * Mathf.Sin(t * selectedSpeed));
            c.localScale = Vector3.one * Mathf.Max(0f, s);
        }
    }

    static float EaseOutBack(float x)
    {
        const float c1 = 1.70158f, c3 = c1 + 1f;
        float u = x - 1f;
        return 1f + c3 * u * u * u + c1 * u * u;
    }
}
