using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class BallController : MonoBehaviour
{
    [SerializeField] GameConfig config;
    [SerializeField] Transform tableTransform;

    Rigidbody _rb;
    IBallInput _input;
    float _boostCooldownTimer;
    bool _boostRequested;

    public float BoostCooldownRemaining => _boostCooldownTimer;

    public void Inject(IBallInput input) => _input = input;
    public void SetTableTransform(Transform t) => tableTransform = t;

    public void ResetSkill()
    {
        _boostCooldownTimer = 0f;
        _boostRequested = false;
    }

    void Awake()
    {
        _rb = GetComponent<Rigidbody>();
        _rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        _rb.interpolation = RigidbodyInterpolation.Interpolate;
    }

    void Update()
    {
        if (_input == null) return;

        _boostCooldownTimer = Mathf.Max(0f, _boostCooldownTimer - Time.deltaTime);

        if (_input.SkillPressedThisFrame && _boostCooldownTimer <= 0f)
            _boostRequested = true;
    }

    void FixedUpdate()
    {
        if (tableTransform != null)
        {
            Vector3 surfaceDown = -tableTransform.up;
            _rb.AddForce(surfaceDown * config.surfaceGravity, ForceMode.Acceleration);
        }

        if (_input == null) return;

        Vector2 move = _input.Move;
        if (move.sqrMagnitude > 0.01f)
        {
            Vector3 force = new Vector3(-move.x, 0f, -move.y) * config.ballPushForce;
            _rb.AddForce(force, ForceMode.Force);
        }

        if (_boostRequested)
        {
            _boostRequested = false;
            Vector3 dir;
            if (move.sqrMagnitude > 0.01f)
                dir = new Vector3(-move.x, 0f, -move.y).normalized;
            else if (_rb.velocity.sqrMagnitude > 0.01f)
                dir = _rb.velocity.normalized;
            else
                dir = Vector3.forward;

            _rb.AddForce(dir * config.boostForce, ForceMode.Impulse);
            _boostCooldownTimer = config.boostCooldown;
        }

        if (_rb.velocity.magnitude > config.ballMaxSpeed)
        {
            _rb.velocity = _rb.velocity.normalized * config.ballMaxSpeed;
        }
    }
}
