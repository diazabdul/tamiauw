using UnityEngine;

public enum InputMode { Keyboard, Arduino, Auto }

public class InputProvider : MonoBehaviour
{
    [SerializeField] InputMode mode = InputMode.Auto;
    [SerializeField] KeyboardPlayerInput playerAKeyboard;
    [SerializeField] KeyboardPlayerInput playerBKeyboard;
    [SerializeField] ArduinoPlayerInput playerAArduino;
    [SerializeField] ArduinoPlayerInput playerBArduino;

    bool _playerAIsTable = true;

    public ITableInput TableInput => _playerAIsTable
        ? (ITableInput)GetActiveInput(true)
        : (ITableInput)GetActiveInput(false);

    public IBallInput BallInput => _playerAIsTable
        ? (IBallInput)GetActiveInput(false)
        : (IBallInput)GetActiveInput(true);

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
