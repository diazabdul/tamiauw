using UnityEngine;
using UnityEngine.Events;

// Pasang di mana saja (prefab HUD, prefab efek). Hubungkan event ke MMF_Player.PlayFeedbacks / StopFeedbacks,
// SetActive, dsb. Semua listener menerima event di frame yang sama, jadi efek, UI, dan getar meja sinkron.
public class TableEventListener : MonoBehaviour
{
    [Header("Peringatan (meter hampir penuh)")]
    public UnityEvent onWarningStart = new UnityEvent();
    public UnityEvent onWarningEnd = new UnityEvent();

    [Header("Hukuman (semua jenis)")]
    public UnityEvent onPunishmentStart = new UnityEvent();
    public UnityEvent onPunishmentEnd = new UnityEvent();

    [Header("Per jenis")]
    public UnityEvent onLockStart = new UnityEvent();
    public UnityEvent onLockEnd = new UnityEvent();
    public UnityEvent onReverseStart = new UnityEvent();
    public UnityEvent onReverseEnd = new UnityEvent();

    void OnEnable()
    {
        TableEvents.WarningStarted += HandleWarningStarted;
        TableEvents.WarningEnded += HandleWarningEnded;
        TableEvents.PunishmentStarted += HandlePunishmentStarted;
        TableEvents.PunishmentEnded += HandlePunishmentEnded;
    }

    void OnDisable()
    {
        TableEvents.WarningStarted -= HandleWarningStarted;
        TableEvents.WarningEnded -= HandleWarningEnded;
        TableEvents.PunishmentStarted -= HandlePunishmentStarted;
        TableEvents.PunishmentEnded -= HandlePunishmentEnded;
    }

    void HandleWarningStarted() => onWarningStart?.Invoke();
    void HandleWarningEnded() => onWarningEnd?.Invoke();

    void HandlePunishmentStarted(TablePunishment type, float duration)
    {
        onPunishmentStart?.Invoke();
        if (type == TablePunishment.Lock) onLockStart?.Invoke();
        else if (type == TablePunishment.Reverse) onReverseStart?.Invoke();
    }

    void HandlePunishmentEnded(TablePunishment type)
    {
        onPunishmentEnd?.Invoke();
        if (type == TablePunishment.Lock) onLockEnd?.Invoke();
        else if (type == TablePunishment.Reverse) onReverseEnd?.Invoke();
    }
}
