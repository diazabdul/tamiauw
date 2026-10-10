using UnityEngine;

public enum ControlSource { Gyro, Analog }

public class TestControllerInput : MonoBehaviour, ITableInput, IBallInput
{
    [SerializeField] ArduinoPlayerInput arduino;
    [SerializeField] TableController tableController;
    [SerializeField] BallController ballController;

    [Header("Profil per Kombinasi")]
    [SerializeField] ControlProfile profileGyroTable;
    [SerializeField] ControlProfile profileGyroball;
    [SerializeField] ControlProfile profileAnalogTable;
    [SerializeField] ControlProfile profileAnalogBall;

    ControlSource _tableSource = ControlSource.Gyro;
    ControlSource _ballSource = ControlSource.Analog;

    Vector2 _smoothedTilt;
    Vector2 _smoothedMove;

    public ControlSource TableSource
    {
        get => _tableSource;
        set => _tableSource = value;
    }

    public ControlSource BallSource
    {
        get => _ballSource;
        set => _ballSource = value;
    }

    public Vector2 Tilt => _smoothedTilt;

    public Vector2 Move
    {
        get
        {
            return _smoothedMove.sqrMagnitude > 0.01f ? _smoothedMove.normalized : Vector2.zero;
        }
    }

    public bool SkillPressedThisFrame => arduino != null && arduino.SkillPressedThisFrame;

    public bool IsConnected => arduino != null && arduino.IsConnected;

    public ControlProfile GetActiveTableProfile()
    {
        return _tableSource == ControlSource.Gyro ? profileGyroTable : profileAnalogTable;
    }

    public ControlProfile GetActiveBallProfile()
    {
        return _ballSource == ControlSource.Gyro ? profileGyroball : profileAnalogBall;
    }

    void Start()
    {
        if (tableController != null) tableController.Inject(this);
        if (ballController != null) ballController.Inject(this);
    }

    void Update()
    {
        if (arduino == null) return;

        // --- Table ---
        Vector2 rawTilt = _tableSource == ControlSource.Gyro ? arduino.Tilt : arduino.Move;
        ControlProfile tp = GetActiveTableProfile();
        Vector2 targetTilt = tp != null ? tp.Apply(rawTilt) : rawTilt;
        float tiltSmooth = tp != null ? tp.smoothing : 0f;
        _smoothedTilt = tiltSmooth > 0f
            ? Vector2.Lerp(_smoothedTilt, targetTilt, 1f - tiltSmooth)
            : targetTilt;

        // --- Ball ---
        Vector2 rawMove = _ballSource == ControlSource.Gyro ? arduino.Tilt : arduino.Move;
        ControlProfile bp = GetActiveBallProfile();
        Vector2 targetMove = bp != null ? bp.Apply(rawMove) : rawMove;
        float moveSmooth = bp != null ? bp.smoothing : 0f;
        _smoothedMove = moveSmooth > 0f
            ? Vector2.Lerp(_smoothedMove, targetMove, 1f - moveSmooth)
            : targetMove;
    }
}
