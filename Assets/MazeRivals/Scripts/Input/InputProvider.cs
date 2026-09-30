using UnityEngine;

public enum InputMode { Keyboard, Arduino }

public class InputProvider : MonoBehaviour
{
    [SerializeField] InputMode mode = InputMode.Keyboard;
    [SerializeField] KeyboardPlayerInput playerAInput;
    [SerializeField] KeyboardPlayerInput playerBInput;

    bool _playerAIsTable = true;

    public ITableInput TableInput => _playerAIsTable ? (ITableInput)playerAInput : (ITableInput)playerBInput;
    public IBallInput BallInput => _playerAIsTable ? (IBallInput)playerBInput : (IBallInput)playerAInput;

    public void SetRoles(bool playerAIsTable)
    {
        _playerAIsTable = playerAIsTable;
    }
}
