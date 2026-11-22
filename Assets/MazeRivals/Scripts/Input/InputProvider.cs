using System;
using UnityEngine;

public enum InputMode { Keyboard, Arduino, Auto }

// Perangkat yang sedang dipakai seorang pemain (untuk petunjuk kontrol di UI).
public enum PlayerDevice { Keyboard, Controller }

public class InputProvider : MonoBehaviour
{
    [SerializeField] InputMode mode = InputMode.Auto;
    [SerializeField] KeyboardPlayerInput playerAKeyboard;
    [SerializeField] KeyboardPlayerInput playerBKeyboard;
    [SerializeField] ArduinoPlayerInput playerAArduino;
    [SerializeField] ArduinoPlayerInput playerBArduino;

    public static InputProvider Instance { get; private set; }

    // Dipanggil saat perangkat salah satu pemain mungkin berganti (controller terhubung/terputus).
    // UI cukup berlangganan dan membaca GetDevice() lagi, tanpa memeriksa tiap frame.
    public static event Action DevicesChanged;

    void OnEnable() => SerialControllerManager.ConnectionChanged += OnControllerConnectionChanged;
    void OnDisable() => SerialControllerManager.ConnectionChanged -= OnControllerConnectionChanged;
    void OnControllerConnectionChanged(int playerId, bool connected) => DevicesChanged?.Invoke();

    bool _playerAIsTable = true;

    void Awake() => Instance = this;

    void Update()
    {
        float a = GameSettings.GetSensitivity(true), b = GameSettings.GetSensitivity(false);
        if (playerAKeyboard != null) playerAKeyboard.SensitivityScale = a;
        if (playerBKeyboard != null) playerBKeyboard.SensitivityScale = b;
        if (playerAArduino != null) playerAArduino.SensitivityScale = a;
        if (playerBArduino != null) playerBArduino.SensitivityScale = b;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    CompositeMenuInput _menuA;
    CompositeMenuInput _menuB;
    CompositeMenuInput _menuAny;

    // Hanya tombol keyboard bersama (Enter/Space/Esc), tanpa input pemain.
    public IMenuInput MenuShared { get; } = new SharedKeyboardMenuInput();

    // Input menu per pemain: keyboard dan Arduino aktif bersamaan, mana pun yang dipakai.
    public IMenuInput MenuA => _menuA ?? (_menuA = new CompositeMenuInput(playerAKeyboard, playerAArduino));
    public IMenuInput MenuB => _menuB ?? (_menuB = new CompositeMenuInput(playerBKeyboard, playerBArduino));
    public IMenuInput GetMenuInput(bool playerA) => playerA ? MenuA : MenuB;

    // Input menu dari siapa saja, ditambah Enter/Space/Esc bersama.
    public IMenuInput MenuAny => _menuAny ?? (_menuAny = new CompositeMenuInput(MenuA, MenuB, MenuShared));

    public ITableInput TableInput => _playerAIsTable
        ? (ITableInput)GetActiveInput(true)
        : (ITableInput)GetActiveInput(false);

    public IBallInput BallInput => _playerAIsTable
        ? (IBallInput)GetActiveInput(false)
        : (IBallInput)GetActiveInput(true);

    public PlayerDevice GetDevice(bool isPlayerA) =>
        UseArduino(isPlayerA ? playerAArduino : playerBArduino) ? PlayerDevice.Controller : PlayerDevice.Keyboard;

    public KeyboardPlayerInput GetKeyboard(bool isPlayerA) => isPlayerA ? playerAKeyboard : playerBKeyboard;

    public void SetRoles(bool playerAIsTable)
    {
        _playerAIsTable = playerAIsTable;
    }

    // Mengembalikan input aktif untuk player (true=A, false=B)
    MonoBehaviour GetActiveInput(bool isPlayerA)
    {
        if (isPlayerA)
        {
            if (UseArduino(playerAArduino))
                return playerAArduino;
            return playerAKeyboard;
        }
        else
        {
            if (UseArduino(playerBArduino))
                return playerBArduino;
            return playerBKeyboard;
        }
    }

    bool UseArduino(ArduinoPlayerInput arduino)
    {
        if (arduino == null) return false;
        if (mode == InputMode.Keyboard) return false;
        if (mode == InputMode.Arduino) return true;
        // Auto: pakai Arduino kalau terhubung
        return arduino.IsConnected;
    }
}
