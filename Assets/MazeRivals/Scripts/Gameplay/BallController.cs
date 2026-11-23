using UnityEngine;

public enum BallState { Unbound, OnTable, Resting, Falling }

// Bola bergerak di dunia 2D (Plane2DWorld) dalam koordinat plane meja, lalu visualnya
// ditempelkan ke permukaan meja tiap frame. Fisika 3D hanya dipakai saat bola jatuh.
[DefaultExecutionOrder(-50)]
[RequireComponent(typeof(Rigidbody))]
public class BallController : MonoBehaviour
{
    [SerializeField] GameConfig config;

    Rigidbody _rb;
    SphereCollider _col;
    IBallInput _input;
    float _boostCooldownTimer;
    bool _boostRequested;

    TableSurface _table;
    Plane2DWorld _world;
    FinishZone _finish;
    TableController _tableCtrl;
    BallState _state = BallState.Unbound;
    Vector2 _restPos;
    Vector2 _lastPlanePos;
    bool _finishFired;
    float _radius;
    float _speedCap;
    bool[] _inZone = new bool[0];

    public float BoostCooldownRemaining => _boostCooldownTimer;
    public BallState State => _state;
    public float LastBoostTime { get; private set; } = -10f;
    public float Radius { get { Init(); return _radius; } }

    public void Inject(IBallInput input) => _input = input;

    public void ResetSkill()
    {
        _boostCooldownTimer = 0f;
        _boostRequested = false;
    }

    void Awake() => Init();

    void Init()
    {
        if (_rb != null) return;
        _rb = GetComponent<Rigidbody>();
        _col = GetComponent<SphereCollider>();
        float scale = Mathf.Max(transform.lossyScale.x, transform.lossyScale.y, transform.lossyScale.z);
        _radius = _col.radius * scale;
        if (GetComponent<BallTrail>() == null) gameObject.AddComponent<BallTrail>();
        EnterKinematic();
    }

    public void BindLevel(TableSurface table, Plane2DWorld world, FinishZone finish)
    {
        Init();
        _table = table;
        _world = world;
        _finish = finish;
        _tableCtrl = table.GetComponent<TableController>();
        _state = BallState.Resting;
        _restPos = table.center;
        _lastPlanePos = _restPos;
        _world.Body.simulated = false;
        _inZone = new bool[world.Zones.Count];
        _world.BumperHit += OnBumperHit;
        _world.WallHit += OnWallHit;
    }

    public void Unbind()
    {
        Init();
        if (_world != null)
        {
            _world.BumperHit -= OnBumperHit;
            _world.WallHit -= OnWallHit;
        }
        EnterKinematic();
        _state = BallState.Unbound;
        _table = null;
        _world = null;
        _finish = null;
    }

    // Taruh bola di plane lalu mulai simulasi.
    public void ResetTo(Vector2 planePos)
    {
        if (_world == null) return;
        EnterKinematic();
        _state = BallState.OnTable;
        _finishFired = false;
        _speedCap = config.ballMaxSpeed;
        System.Array.Clear(_inZone, 0, _inZone.Length);

        Rigidbody2D body = _world.Body;
        body.simulated = true;
        body.position = planePos;
        body.transform.position = planePos;
        body.velocity = Vector2.zero;
        _lastPlanePos = planePos;
        SyncVisual();
    }

    // Diam di plane (menunggu respawn), tetap ikut miring bersama meja.
    public void PlaceAtRest(Vector2 planePos)
    {
        if (_world == null) return;
        EnterKinematic();
        _state = BallState.Resting;
        _restPos = planePos;
        _lastPlanePos = planePos;
        _world.Body.simulated = false;
        SyncVisual();
    }

    public void Freeze()
    {
        if (_world != null && _world.Body != null)
            _world.Body.velocity = Vector2.zero;
        if (_state == BallState.Falling)
        {
            _rb.velocity = Vector3.zero;
            _rb.angularVelocity = Vector3.zero;
        }
    }

    void EnterKinematic()
    {
        _rb.interpolation = RigidbodyInterpolation.None;
        if (!_rb.isKinematic)
        {
            _rb.velocity = Vector3.zero;
            _rb.angularVelocity = Vector3.zero;
        }
        _rb.collisionDetectionMode = CollisionDetectionMode.Discrete;
        _rb.isKinematic = true;
        _col.enabled = false;
    }

    void BeginFall(bool burned = false)
    {
        Sfx.Play(SfxId.BallFall);
        Vector2 v = _world.Body.velocity;
        Vector3 worldVelocity = _table.transform.TransformDirection(new Vector3(v.x, 0f, v.y));

        _world.Body.simulated = false;
        _state = BallState.Falling;

        Physics.SyncTransforms();
        _col.isTrigger = true;
        _col.enabled = true;
        _rb.isKinematic = false;
        _rb.useGravity = true;
        _rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        _rb.interpolation = RigidbodyInterpolation.Interpolate;
        _rb.velocity = worldVelocity;
        _rb.angularVelocity = Vector3.zero;

        if (burned)
        {
            // Terbakar: terlempar ke atas sambil berputar, api dan asap.
            _rb.velocity = worldVelocity * 0.5f + Vector3.up * 6f;
            _rb.angularVelocity = new Vector3(Random.Range(-12f, 12f), 0f, Random.Range(-12f, 12f));
            StoveBurnFx.Play(gameObject, _radius);
        }
    }

    void Update()
    {
        if (_input == null) return;

        _boostCooldownTimer = Mathf.Max(0f, _boostCooldownTimer - Time.deltaTime);

        if (SkillRules.Enabled && _input.SkillPressedThisFrame && _boostCooldownTimer <= 0f)
            _boostRequested = true;
    }

    void FixedUpdate()
    {
        if (_state != BallState.OnTable) return;
        if (_table == null || _world == null)
        {
            _state = BallState.Unbound;
            return;
        }

        Rigidbody2D body = _world.Body;

        // Rotasi logis (tanpa getaran visual) supaya getar meja tidak memengaruhi gerak bola.
        Quaternion tableRot = _tableCtrl != null ? _tableCtrl.LogicalRotation : _table.transform.rotation;
        Vector3 gLocal = Quaternion.Inverse(tableRot) * Physics.gravity;
        body.AddForce(new Vector2(gLocal.x, gLocal.z) * (config.planeGravityScale * body.mass));

        ApplyZones(body);

        if (_input != null)
        {
            Vector2 move = _input.Move;
            Vector2 push = new Vector2(-move.x, -move.y);
            if (move.sqrMagnitude > 0.01f)
                body.AddForce(push * config.ballPushForce);

            if (_boostRequested)
            {
                _boostRequested = false;
                Vector2 dir;
                if (move.sqrMagnitude > 0.01f)
                    dir = push.normalized;
                else if (body.velocity.sqrMagnitude > 0.01f)
                    dir = body.velocity.normalized;
                else
                    dir = Vector2.up;

                Sfx.Play(SfxId.BallBoost);
                LastBoostTime = Time.time;
                body.velocity += dir * config.boostForce;
                _speedCap = Mathf.Max(_speedCap, body.velocity.magnitude);
                _boostCooldownTimer = config.boostCooldown;
            }
        }

        _speedCap = Mathf.MoveTowards(_speedCap, config.ballMaxSpeed, config.overSpeedDecay * Time.fixedDeltaTime);
        if (body.velocity.magnitude > _speedCap)
            body.velocity = body.velocity.normalized * _speedCap;

        Vector2 p = body.position;

        if (!_table.Contains(p))
        {
            BeginFall();
            return;
        }

        var holes = _world.Holes;
        for (int i = 0; i < holes.Count; i++)
        {
            float r = holes[i].radius - config.holeFallMargin;
            if ((p - holes[i].position).sqrMagnitude < r * r)
            {
                BeginFall();
                return;
            }
        }

        var stoves = StoveTrap.All;
        for (int i = 0; i < stoves.Count; i++)
        {
            if (!stoves[i].IsDeadly) continue;
            if (stoves[i].Hits(p, _table.WorldToPlane(stoves[i].transform.position), _radius))
            {
                BeginFall(true);
                return;
            }
        }

        if (!_finishFired && _finish != null
            && _finish.ContainsWorldPoint(_table.PlaneToWorld(p, _radius), _radius))
        {
            _finishFired = true;
            _finish.onBallFinish?.Invoke();
        }
    }

    void ApplyZones(Rigidbody2D body)
    {
        var zones = _world.Zones;
        Vector2 p = body.position;
        float drag = config.ballLinearDrag;
        Vector2 force = Vector2.zero;
        bool inFan = false;

        for (int i = 0; i < zones.Count; i++)
        {
            bool inside = zones[i].Contains(p);
            bool entered = inside && !_inZone[i];
            _inZone[i] = inside;
            if (!inside) continue;

            Plane2DWorld.ZoneInfo z = zones[i];
            switch (z.type)
            {
                case ZoneType.Sticky:
                    drag += z.strength;
                    if (entered) Sfx.Play(SfxId.ZoneSticky);
                    break;
                case ZoneType.Slippery:
                    drag *= z.strength;
                    if (entered) Sfx.Play(SfxId.ZoneSlippery);
                    break;
                case ZoneType.Fan:
                    force += z.forward * z.strength;
                    inFan = true;
                    break;
                case ZoneType.BoostPad:
                    if (entered)
                    {
                        Sfx.Play(SfxId.ZoneBoostpad);
                        body.velocity += z.forward * z.strength;
                        _speedCap = Mathf.Max(_speedCap, body.velocity.magnitude);
                    }
                    break;
            }
        }

        if (inFan) Sfx.SetLoop(SfxId.ZoneFanLoop, 1f);

        body.drag = drag;
        if (force != Vector2.zero)
            body.AddForce(force * body.mass);
    }

    // Gesekan pelan di sepanjang pagar diabaikan; makin cepat benturan, makin keras suaranya.
    void OnWallHit(float speed)
    {
        if (_state != BallState.OnTable || speed < 0.6f) return;
        float loudness = Mathf.Lerp(0.35f, 1f, Mathf.Clamp01(speed / Mathf.Max(0.1f, config.ballMaxSpeed)));
        Sfx.Play(SfxId.BallWall, loudness);
    }

    void OnBumperHit(Vector2 direction, float strength)
    {
        if (_state != BallState.OnTable) return;
        Sfx.Play(SfxId.BallBumper);
        Rigidbody2D body = _world.Body;
        float speed = Mathf.Max(strength, body.velocity.magnitude);
        body.velocity = direction * speed;
        _speedCap = Mathf.Max(_speedCap, speed);
    }

    // Gulir bola: volume mengikuti kecepatan, nada naik dari 0.7x sampai 1.6x. Diam/jatuh/dibekukan = hening.
    void UpdateRollSound()
    {
        float level = 0f;
        if (_state == BallState.OnTable && _world != null && _world.Body != null && Time.timeScale > 0f)
        {
            float speed = _world.Body.velocity.magnitude;
            level = Mathf.InverseLerp(0.2f, Mathf.Max(0.5f, config.ballMaxSpeed), speed);
        }
        Sfx.SetLoop(SfxId.BallRollLoop, level * 0.8f, Mathf.Lerp(0.8f, 1.3f, level));
    }

    void LateUpdate()
    {
        UpdateRollSound();
        if (_state == BallState.OnTable || _state == BallState.Resting)
        {
            if (_table == null || _world == null)
            {
                _state = BallState.Unbound;
                return;
            }
            SyncVisual();
        }
    }

    void SyncVisual()
    {
        Vector2 p = _state == BallState.OnTable ? (Vector2)_world.Body.transform.position : _restPos;
        transform.position = _table.PlaneToWorld(p, _radius);

        Vector2 d = p - _lastPlanePos;
        if (d.sqrMagnitude > 1e-8f)
        {
            Vector3 worldDir = _table.transform.TransformDirection(new Vector3(d.x, 0f, d.y)).normalized;
            Vector3 axis = Vector3.Cross(_table.transform.up, worldDir);
            float angle = d.magnitude / Mathf.Max(_radius, 0.01f) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.AngleAxis(angle, axis) * transform.rotation;
        }
        _lastPlanePos = p;
    }
}
