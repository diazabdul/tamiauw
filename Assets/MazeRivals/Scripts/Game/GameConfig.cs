using UnityEngine;

[CreateAssetMenu(fileName = "GameConfig", menuName = "Maze Rivals/Game Config")]
public class GameConfig : ScriptableObject
{
    [Header("Table")]
    public float maxTiltAngle = 12f;

    [Tooltip("Pengaturan hukuman meja (kunci/reverse). Kosong = hukuman nonaktif.")]
    public TablePunishmentSettings punishment;

    [Header("Table - Deteksi Tahan Arah")]
    [Tooltip("Persentase dari kemiringan maksimal (0-1). Kalau SALAH SATU sumbu (pitch atau roll) mencapai nilai ini, meter naik.")]
    [Range(0.1f, 1f)] public float tiltHoldThreshold = 0.7f;
    [Tooltip("Detik menahan di atas ambang sampai meter penuh (0 -> 1).")]
    [Min(0.1f)] public float tiltMaxHoldTime = 3f;
    [Tooltip("Detik sampai meter kosong lagi saat meja tidak di atas ambang (1 -> 0).")]
    [Min(0.1f)] public float tiltRecoverTime = 2f;

    [Header("Ball")]
    public float ballPushForce = 2f;
    public float ballMaxSpeed = 8f;
    public float boostForce = 10f;
    public float boostCooldown = 5f;

    [Header("Ball - Fisika Bidang Meja (2D)")]
    [Tooltip("Pengali gravitasi yang sejajar bidang meja. Makin besar, bola makin cepat meluncur saat meja miring.")]
    public float planeGravityScale = 1f;
    [Tooltip("Hambatan gerak bola (drag).")]
    public float ballLinearDrag = 0.3f;
    [Tooltip("Pantulan bola saat menabrak pagar (0 = tidak memantul).")]
    [Range(0f, 1f)] public float wallBounciness = 0.4f;
    [Tooltip("Bola jatuh ke lubang saat pusatnya lebih dekat dari (radius lubang - nilai ini).")]
    public float holeFallMargin = 0.1f;
    [Tooltip("Seberapa cepat batas kecepatan kembali ke ballMaxSpeed setelah boost pad/bumper (m/s per detik).")]
    public float overSpeedDecay = 6f;

    [Header("Trap")]
    public float trapDuration = 2f;
    public float trapCooldown = 8f;

    [Header("Round")]
    public float roundDuration = 60f;
    public int roundsPerMatch = 4;
    [Tooltip("Pasangan ronde tambahan (DEUCE) kalau skor seri setelah ronde reguler. Tiap pasangan = 2 ronde dengan peran bertukar. 0 = tanpa deuce.")]
    [Min(0)] public int deucePairs = 1;
    public int ballLives = 3;
    public float respawnDelay = 1f;

    [Header("Arduino - Tilt (MPU6050)")]
    public float tiltFullAngle = 25f;
    public float tiltDeadzone = 2f;
    public bool invertTiltX = false;
    public bool invertTiltY = false;
    public bool swapTiltAxes = false;

    [Header("Arduino - Joystick")]
    public float joystickDeadzone = 0.1f;
    public bool invertJoyX = false;
    public bool invertJoyY = false;
}
