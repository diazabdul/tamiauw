using UnityEngine;

public class ArduinoPlayerInput : MonoBehaviour, ITableInput, IBallInput, IMenuInput
{
    // Navigasi menu dengan joystick: langkah terpicu saat melewati Press, aktif lagi setelah kembali di bawah Release.
    const float NavPress = 0.6f;
    const float NavRelease = 0.3f;

    [SerializeField] SerialControllerManager serialManager;
    [SerializeField] GameConfig config;
    [SerializeField] int playerId = 1;

    // Kalibrasi tilt
    float _pitchOffset;
    float _rollOffset;
    bool _calibrated;
    float _calibAccumPitch;
    float _calibAccumRoll;
    int _calibSamples;
    float _calibTimer;
    bool _calibrating;

    // Kalibrasi joystick (netral)
    float _joyXCenter = 512f;
    float _joyYCenter = 512f;
    bool _joyCentered;
    float _joyCenterAccumX;
    float _joyCenterAccumY;
    int _joyCenterSamples;

    // State
    Vector2 _tilt;
    Vector2 _move;
    bool _skillPressed;
    bool _skillPrevious;
    bool _skillThisFrame;

    // Menu
    int _menuH;
    int _menuV;
    bool _navHeldX;
    bool _navHeldY;
    bool _backPrevious;
    bool _backThisFrame;

    // Pengali sensitivitas dari Settings (diatur InputProvider).
    public float SensitivityScale { get; set; } = 1f;

    public Vector2 Tilt => _tilt;
    public Vector2 Move => _move.sqrMagnitude > 0.01f ? _move.normalized : Vector2.zero;
    public bool SkillPressedThisFrame => _skillThisFrame;

    // IMenuInput — joystick untuk navigasi, tombol skill konfirmasi, tekan joystick (SW) kembali
    public int HorizontalStep => _menuH;
    public int VerticalStep => _menuV;
    public bool ConfirmPressed => _skillThisFrame;
    public bool BackPressed => _backThisFrame;

    public bool IsConnected => serialManager != null && serialManager.IsConnected(playerId);

    public void SetPlayerId(int id) => playerId = id;
    public void SetSerialManager(SerialControllerManager mgr) => serialManager = mgr;
    public void SetConfig(GameConfig cfg) => config = cfg;

    public void StartCalibration()
    {
        _calibrating = true;
        _calibTimer = 0.5f;
        _calibAccumPitch = 0f;
        _calibAccumRoll = 0f;
        _calibSamples = 0;
    }

    public void ResetCalibration()
    {
        _pitchOffset = 0f;
        _rollOffset = 0f;
        _calibrated = false;
    }

    void Update()
    {
        if (serialManager == null || config == null) return;

        ControllerData data = serialManager.GetData(playerId);
        _menuH = 0;
        _menuV = 0;
        _backThisFrame = false;

        if (!data.connected)
        {
            _tilt = Vector2.zero;
            _move = Vector2.zero;
            _skillThisFrame = false;
            return;
        }

        // --- Kalibrasi joystick (otomatis dari sampel awal) ---
        // Hanya mulai sampling setelah data valid (nilai joystick > 100)
        if (!_joyCentered)
        {
            if (data.joyX > 100 && data.joyY > 100)
            {
                _joyCenterAccumX += data.joyX;
                _joyCenterAccumY += data.joyY;
                _joyCenterSamples++;
                if (_joyCenterSamples >= 30)
                {
                    _joyXCenter = _joyCenterAccumX / _joyCenterSamples;
                    _joyYCenter = _joyCenterAccumY / _joyCenterSamples;
                    _joyCentered = true;
                    Debug.Log("Joystick Player " + playerId + " terkalibrasi: center=("
                        + _joyXCenter.ToString("F0") + ", " + _joyYCenter.ToString("F0") + ")");
                }
            }

            // Selama belum terkalibrasi, jangan gerakkan
            _move = Vector2.zero;
            _skillThisFrame = false;
            return;
        }

        // --- Kalibrasi tilt (saat diminta) ---
        if (_calibrating)
        {
            _calibAccumPitch += data.pitch;
            _calibAccumRoll += data.roll;
            _calibSamples++;
            _calibTimer -= Time.deltaTime;

            if (_calibTimer <= 0f)
            {
                _pitchOffset = _calibAccumPitch / _calibSamples;
                _rollOffset = _calibAccumRoll / _calibSamples;
                _calibrated = true;
                _calibrating = false;
            }
        }

        // --- Hitung Tilt ---
        float rawPitch = data.pitch - _pitchOffset;
        float rawRoll = data.roll - _rollOffset;

        if (config.swapTiltAxes)
        {
            float temp = rawPitch;
            rawPitch = rawRoll;
            rawRoll = temp;
        }

        float tiltX = NormalizeWithDeadzone(rawRoll, config.tiltFullAngle, config.tiltDeadzone);
        float tiltY = NormalizeWithDeadzone(rawPitch, config.tiltFullAngle, config.tiltDeadzone);

        if (config.invertTiltX) tiltX = -tiltX;
        if (config.invertTiltY) tiltY = -tiltY;

        _tilt = new Vector2(Mathf.Clamp(tiltX * SensitivityScale, -1f, 1f), Mathf.Clamp(tiltY * SensitivityScale, -1f, 1f));

        // --- Hitung Move (joystick) ---
        float joyNormX = (data.joyX - _joyXCenter) / 512f;
        float joyNormY = -(data.joyY - _joyYCenter) / 512f;

        joyNormX = ApplyDeadzone(joyNormX, config.joystickDeadzone);
        joyNormY = ApplyDeadzone(joyNormY, config.joystickDeadzone);

        if (config.invertJoyX) joyNormX = -joyNormX;
        if (config.invertJoyY) joyNormY = -joyNormY;

        _move = new Vector2(
            Mathf.Clamp(joyNormX, -1f, 1f),
            Mathf.Clamp(joyNormY, -1f, 1f)
        );

        // --- Skill (edge detection) ---
        bool currentSkill = data.skill == 1;
        _skillThisFrame = currentSkill && !_skillPrevious;
        _skillPrevious = currentSkill;

        // --- Menu ---
        _menuH = NavStep(_move.x, ref _navHeldX);
        _menuV = NavStep(_move.y, ref _navHeldY);

        bool currentBack = data.back == 1;
        _backThisFrame = currentBack && !_backPrevious;
        _backPrevious = currentBack;
    }

    static int NavStep(float axis, ref bool held)
    {
        if (held)
        {
            if (Mathf.Abs(axis) < NavRelease) held = false;
            return 0;
        }
        if (Mathf.Abs(axis) >= NavPress)
        {
            held = true;
            return axis > 0f ? 1 : -1;
        }
        return 0;
    }

    float NormalizeWithDeadzone(float angle, float fullAngle, float deadzone)
    {
        if (Mathf.Abs(angle) < deadzone) return 0f;
        float sign = Mathf.Sign(angle);
        float value = (Mathf.Abs(angle) - deadzone) / (fullAngle - deadzone);
        return sign * Mathf.Clamp01(value);
    }

    float ApplyDeadzone(float value, float deadzone)
    {
        if (Mathf.Abs(value) < deadzone) return 0f;
        float sign = Mathf.Sign(value);
        return sign * (Mathf.Abs(value) - deadzone) / (1f - deadzone);
    }
}
