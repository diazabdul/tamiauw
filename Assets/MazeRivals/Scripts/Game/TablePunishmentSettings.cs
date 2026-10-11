using UnityEngine;

public enum TablePunishment { None, Lock, Reverse }

// Hukuman untuk pemain meja saat meter tahan-kemiringan penuh. Jenis hukuman dipilih acak dari yang aktif.
[CreateAssetMenu(fileName = "TablePunishmentSettings", menuName = "Maze Rivals/Table Punishment Settings")]
public class TablePunishmentSettings : ScriptableObject
{
    [Header("Peringatan")]
    [Tooltip("Meter (0-1) mulai dianggap 'hampir penuh'. Event peringatan dikirim saat melewati nilai ini.")]
    [Range(0.1f, 0.99f)] public float warningThreshold = 0.8f;

    [Header("Callout (slow motion saat hukuman mulai)")]
    [Tooltip("Lama slow motion dalam detik waktu nyata. 0 = tanpa slow motion.")]
    [Min(0f)] public float calloutDuration = 0.7f;
    [Tooltip("Kecepatan waktu selama callout (1 = normal).")]
    [Range(0.05f, 1f)] public float calloutTimeScale = 0.15f;

    [Header("Kunci")]
    public bool enableLock = true;
    [Tooltip("Lama meja terkunci (detik).")]
    [Min(0.1f)] public float lockDuration = 2f;
    [Tooltip("Kecepatan meja kembali rata saat terkunci (derajat per detik).")]
    [Min(1f)] public float lockReturnSpeed = 40f;

    [Header("Reverse")]
    public bool enableReverse = true;
    [Tooltip("Lama kontrol meja terbalik (detik).")]
    [Min(0.1f)] public float reverseDuration = 3f;

    public float DurationOf(TablePunishment type)
    {
        switch (type)
        {
            case TablePunishment.Lock: return lockDuration;
            case TablePunishment.Reverse: return reverseDuration;
            default: return 0f;
        }
    }

    public TablePunishment PickRandom()
    {
        if (enableLock && enableReverse)
            return Random.value < 0.5f ? TablePunishment.Lock : TablePunishment.Reverse;
        if (enableLock) return TablePunishment.Lock;
        if (enableReverse) return TablePunishment.Reverse;
        return TablePunishment.None;
    }
}
