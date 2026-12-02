using UnityEngine;
using UnityEngine.UI;

// Petunjuk kontrol di menu yang otomatis berganti mengikuti perangkat Player 1 (InputProvider.GetDevice),
// diperbarui lewat event InputProvider.DevicesChanged (bukan tiap frame):
// keyboard/mouse atau controller Arduino. Pasang di induk kedua petunjuk, lalu isi dua objek petunjuk.
public class DeviceHint : MonoBehaviour
{
    [Tooltip("Petunjuk keyboard. Kosongkan untuk memakai anak bernama \"Hint\" yang punya Image (gambar petunjuk).")]
    [SerializeField] GameObject keyboardHint;
    [SerializeField] GameObject controllerHint;
    [SerializeField] bool playerA = true;

    bool _hasState;
    PlayerDevice _device;

    void Awake()
    {
        if (keyboardHint != null) return;
        foreach (Transform c in transform)
            if (c.name == "Hint" && c.GetComponent<Image>() != null && c.gameObject.activeSelf) { keyboardHint = c.gameObject; break; }
    }

    void OnEnable()
    {
        InputProvider.DevicesChanged += Refresh;
        _hasState = false;
        Refresh();
    }

    void OnDisable() => InputProvider.DevicesChanged -= Refresh;

    // Untuk UI yang dibuat lewat kode (mis. tutorial): atur petunjuk keyboard/controller lalu segarkan.
    public void Setup(GameObject keyboard, GameObject controller, bool forPlayerA = true)
    {
        keyboardHint = keyboard;
        controllerHint = controller;
        playerA = forPlayerA;
        _hasState = false;
        Refresh();
    }

    void Refresh()
    {
        var provider = InputProvider.Instance;
        PlayerDevice d = provider != null ? provider.GetDevice(playerA) : PlayerDevice.Keyboard;
        if (_hasState && d == _device) return;
        _hasState = true;
        _device = d;
        bool keyboard = d == PlayerDevice.Keyboard;
        if (keyboardHint != null) keyboardHint.SetActive(keyboard);
        if (controllerHint != null) controllerHint.SetActive(!keyboard);
    }
}
