using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class TableController : MonoBehaviour
{
    [SerializeField] GameConfig config;
    [SerializeField] TrapGate[] trapGates;

    Rigidbody _rb;
    ITableInput _input;
    LevelData _level;
    float _trapCooldownTimer;
    readonly TiltHoldDetector _holdDetector = new TiltHoldDetector();

    public float TrapCooldownRemaining => _trapCooldownTimer;
    public float TiltHoldValue => _holdDetector.Value;
    public bool IsHoldingTilt => _holdDetector.IsHolding;

    public void Inject(ITableInput input) => _input = input;
    public void SetLevel(LevelData level) => _level = level;

    public void ResetSkill()
    {
        _trapCooldownTimer = 0f;
        _holdDetector.Reset();
        if (trapGates != null)
        {
            foreach (var gate in trapGates)
                if (gate != null) gate.ForceClose();
        }
    }

    void Awake()
    {
        _rb = GetComponent<Rigidbody>();
        _rb.isKinematic = true;
        _rb.interpolation = RigidbodyInterpolation.Interpolate;
    }

    void Update()
    {
        if (_input == null) return;

        _trapCooldownTimer = Mathf.Max(0f, _trapCooldownTimer - Time.deltaTime);
        _holdDetector.Tick(_input.Tilt, Time.deltaTime, config);

        if (_input.SkillPressedThisFrame && _trapCooldownTimer <= 0f && trapGates != null && trapGates.Length > 0)
        {
            foreach (var gate in trapGates)
                if (gate != null) gate.Activate(config.trapDuration);
            _trapCooldownTimer = config.trapCooldown;
        }
    }

    void FixedUpdate()
    {
        if (_input == null) return;

        Vector2 tilt = _input.Tilt;
        float maxPitch = _level != null ? _level.maxPitch : config.maxTiltAngle;
        float maxRoll = _level != null ? _level.maxRoll : config.maxTiltAngle;

        float angleX = -tilt.y * maxPitch;
        float angleZ = tilt.x * maxRoll;

        Quaternion target = Quaternion.Euler(angleX, 0f, angleZ);
        _rb.MoveRotation(target);
    }
}
