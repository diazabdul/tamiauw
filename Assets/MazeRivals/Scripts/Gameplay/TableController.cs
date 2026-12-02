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

    Quaternion _logicalRotation = Quaternion.identity;
    bool _warning;
    TablePunishment _punishment = TablePunishment.None;
    float _punishTimer;
    float _punishDuration;
    bool _missingSettingsLogged;

    public float TrapCooldownRemaining => _trapCooldownTimer;
    public bool IsHoldingTilt => _holdDetector.IsHolding;
    public TablePunishment ActivePunishment => _punishment;

    // Saat dihukum, meter menjadi hitung mundur sisa hukuman (1 -> 0).
    public float TiltHoldValue => _punishment != TablePunishment.None
        ? Mathf.Clamp01(_punishTimer / _punishDuration)
        : _holdDetector.Value;

    // Rotasi meja tanpa getaran visual. Dipakai fisika bola.
    public Quaternion LogicalRotation => _logicalRotation;

    public void Inject(ITableInput input) => _input = input;
    public void SetLevel(LevelData level) => _level = level;

    public void ResetSkill()
    {
        _trapCooldownTimer = 0f;
        _holdDetector.Reset();
        EndPunishment();
        SetWarning(false);
        if (trapGates != null)
        {
            foreach (var gate in trapGates)
                if (gate != null) gate.ForceClose();
        }
        for (int i = 0; i < StoveTrap.All.Count; i++) StoveTrap.All[i].ForceReset();
    }

    public void ResetTilt()
    {
        _logicalRotation = Quaternion.identity;
        _rb.MoveRotation(Quaternion.identity);
    }

    void Awake()
    {
        _rb = GetComponent<Rigidbody>();
        _rb.isKinematic = true;
        _rb.interpolation = RigidbodyInterpolation.Interpolate;
    }

    void OnDisable()
    {
        EndPunishment();
        SetWarning(false);
    }

    void Update()
    {
        if (_input == null) return;

        _trapCooldownTimer = Mathf.Max(0f, _trapCooldownTimer - Time.deltaTime);
        UpdatePunishment();

        bool hasTraps = (trapGates != null && trapGates.Length > 0) || StoveTrap.All.Count > 0;
        if (SkillRules.Enabled && _input.SkillPressedThisFrame && _trapCooldownTimer <= 0f && hasTraps)
        {
            Sfx.Play(SfxId.TableTrap);
            if (trapGates != null)
                foreach (var gate in trapGates)
                    if (gate != null) gate.Activate(config.trapDuration);
            for (int i = 0; i < StoveTrap.All.Count; i++) StoveTrap.All[i].Activate();
            _trapCooldownTimer = config.trapCooldown;
        }
    }

    void UpdatePunishment()
    {
        if (_punishment != TablePunishment.None)
        {
            _punishTimer -= Time.deltaTime;
            if (_punishTimer <= 0f)
            {
                EndPunishment();
                _holdDetector.Reset();
            }
            return;
        }

        _holdDetector.Tick(_input.Tilt, Time.deltaTime, config);

        // Hukuman hanya di level sungguhan (dimuat RoundManager), bukan di scene uji controller.
        if (_level == null) return;

        TablePunishmentSettings settings = config.punishment;
        if (settings == null)
        {
            if (!_missingSettingsLogged)
            {
                _missingSettingsLogged = true;
                Debug.LogWarning("GameConfig.punishment kosong: hukuman meja nonaktif. Jalankan Rebuild Bootstrapper atau isi manual.");
            }
            return;
        }

        float value = _holdDetector.Value;
        if (!_warning && value >= settings.warningThreshold) SetWarning(true);
        else if (_warning && value < settings.warningThreshold - 0.05f) SetWarning(false);

        if (value >= 1f)
        {
            TablePunishment type = settings.PickRandom();
            if (type != TablePunishment.None)
                StartPunishment(type, settings.DurationOf(type));
        }
    }

    void StartPunishment(TablePunishment type, float duration)
    {
        SetWarning(false);
        _punishment = type;
        _punishDuration = duration;
        _punishTimer = duration;
        TableEvents.RaisePunishmentStarted(type, duration);
    }

    void EndPunishment()
    {
        if (_punishment == TablePunishment.None) return;
        TablePunishment ended = _punishment;
        _punishment = TablePunishment.None;
        _punishTimer = 0f;
        TableEvents.RaisePunishmentEnded(ended);
    }

    void SetWarning(bool on)
    {
        if (_warning == on) return;
        _warning = on;
        if (on) TableEvents.RaiseWarningStarted();
        else TableEvents.RaiseWarningEnded();
    }

    void FixedUpdate()
    {
        if (_input == null) return;

        Quaternion previousRotation = _logicalRotation;

        if (_punishment == TablePunishment.Lock)
        {
            float step = config.punishment.lockReturnSpeed * Time.fixedDeltaTime;
            _logicalRotation = Quaternion.RotateTowards(_logicalRotation, Quaternion.identity, step);
        }
        else
        {
            Vector2 tilt = _input.Tilt;
            if (_punishment == TablePunishment.Reverse) tilt = -tilt;

            float maxPitch = _level != null ? _level.maxPitch : config.maxTiltAngle;
            float maxRoll = _level != null ? _level.maxRoll : config.maxTiltAngle;
            _logicalRotation = Quaternion.Euler(-tilt.y * maxPitch, 0f, tilt.x * maxRoll);
        }

        TableShakeSource shake = TableShakeSource.Current;
        Quaternion visual = shake != null ? _logicalRotation * shake.Offset : _logicalRotation;
        _rb.MoveRotation(visual);

        // Derit kayu: volume mengikuti kecepatan miring (derajat per detik), bukan besar kemiringannya.
        float angularSpeed = Quaternion.Angle(previousRotation, _logicalRotation) / Mathf.Max(0.0001f, Time.fixedDeltaTime);
        float tiltLevel = Mathf.Clamp01((angularSpeed - 8f) / 40f) * 0.7f;   // gerak kecil/diam = hening
        Sfx.SetLoop(SfxId.TableTiltLoop, tiltLevel, Mathf.Lerp(0.85f, 1.2f, tiltLevel));
    }
}
