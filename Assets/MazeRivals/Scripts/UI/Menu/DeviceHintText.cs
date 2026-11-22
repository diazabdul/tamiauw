using TMPro;
using UnityEngine;

// Teks petunjuk satu baris yang berganti isi mengikuti perangkat Player 1: keyboard atau controller Arduino.
[RequireComponent(typeof(TMP_Text))]
public class DeviceHintText : MonoBehaviour
{
    [SerializeField, TextArea] string keyboardText;
    [SerializeField, TextArea] string controllerText;
    [SerializeField] bool playerA = true;

    TMP_Text _text;
    bool _hasState;
    PlayerDevice _device;

    void Awake() => _text = GetComponent<TMP_Text>();

    void OnEnable()
    {
        InputProvider.DevicesChanged += Refresh;
        _hasState = false;
        Refresh();
    }

    void OnDisable() => InputProvider.DevicesChanged -= Refresh;

    void Refresh()
    {
        var provider = InputProvider.Instance;
        PlayerDevice d = provider != null ? provider.GetDevice(playerA) : PlayerDevice.Keyboard;
        if (_hasState && d == _device) return;
        _hasState = true;
        _device = d;
        _text.text = d == PlayerDevice.Keyboard ? keyboardText : controllerText;
    }
}
