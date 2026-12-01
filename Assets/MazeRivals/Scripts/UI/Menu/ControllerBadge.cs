using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Lencana tombol controller Arduino untuk petunjuk kontrol: HIJAU "OK" (konfirmasi / skill) atau MERAH "BACK" (kembali).
// Dipakai berpasangan dengan keycap keyboard lewat DeviceHint. Tanpa aset baru: pil berwarna dibuat dari sprite UiKit.
[ExecuteAlways]
public class ControllerBadge : MonoBehaviour
{
    public enum Kind { Confirm, Back }

    public static readonly Color GreenButton = new Color32(60, 190, 90, 255);
    public static readonly Color RedButton = new Color32(235, 70, 70, 255);

    [SerializeField] Kind kind = Kind.Confirm;
    [SerializeField] float height = 56f;

    public Kind BadgeKind { get => kind; set { kind = value; Rebuild(); } }

    void Awake() => Build();

    // Membuat anak-anak yang belum ada (idempoten). Dipanggil juga oleh menu editor agar tersimpan di prefab.
    public void Build()
    {
        bool confirm = kind == Kind.Confirm;
        float width = confirm ? 80f : 112f;

        if (!TryGetComponent(out LayoutElement le)) le = gameObject.AddComponent<LayoutElement>();
        le.minWidth = le.preferredWidth = width;
        le.minHeight = le.preferredHeight = height;

        if (!TryGetComponent(out Image img)) img = gameObject.AddComponent<Image>();
        img.sprite = UiKit.Round;
        img.type = Image.Type.Sliced;
        img.color = confirm ? GreenButton : RedButton;
        img.raycastTarget = false;

        Transform t = transform.Find("Label");
        TextMeshProUGUI label;
        if (t == null)
        {
            var go = new GameObject("Label", typeof(RectTransform));
            go.transform.SetParent(transform, false);
            var lrt = (RectTransform)go.transform;
            lrt.anchorMin = Vector2.zero; lrt.anchorMax = Vector2.one;
            lrt.offsetMin = lrt.offsetMax = Vector2.zero;
            label = go.AddComponent<TextMeshProUGUI>();
            if (UiKit.Font != null) label.font = UiKit.Font;
            label.fontSize = 26f;
            label.fontStyle = FontStyles.Bold;
            label.alignment = TextAlignmentOptions.Center;
            label.enableWordWrapping = false;
            label.raycastTarget = false;
        }
        else label = t.GetComponent<TextMeshProUGUI>();
        label.color = Color.white;
        label.text = confirm ? "OK" : "BACK";
    }

    void Rebuild() { if (isActiveAndEnabled || !Application.isPlaying) Build(); }

    // Membuat lencana baru sebagai anak parent (untuk builder editor dan UI buatan kode).
    public static ControllerBadge Create(Transform parent, Kind kind)
    {
        var go = new GameObject(kind == Kind.Confirm ? "Badge_OK" : "Badge_BACK", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var b = go.AddComponent<ControllerBadge>();
        b.kind = kind;
        b.Build();
        return b;
    }
}
