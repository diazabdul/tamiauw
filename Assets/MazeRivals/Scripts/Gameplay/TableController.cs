using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class TableController : MonoBehaviour
{
    [SerializeField] GameConfig config;
    [SerializeField] TrapGate[] trapGates;

    Rigidbody _rb;
    ITableInput _input;
    float _trapCooldownTimer;

    public float TrapCooldownRemaining => _trapCooldownTimer;

    public void Inject(ITableInput input) => _input = input;

    public void ResetSkill()
    {
        _trapCooldownTimer = 0f;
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
    }

    void Update()
    {
        if (_input == null) return;

        _trapCooldownTimer = Mathf.Max(0f, _trapCooldownTimer - Time.deltaTime);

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
        float maxAngle = config.maxTiltAngle;

        float angleX = -tilt.y * maxAngle;
        float angleZ = tilt.x * maxAngle;

        Quaternion target = Quaternion.Euler(angleX, 0f, angleZ);
        _rb.MoveRotation(target);
    }
}
