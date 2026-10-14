// Daftar semua suara. Nama enum = nama file tanpa awalan "sfx_" dalam PascalCase:
// BallWall -> sfx_ball_wall_01..03.wav. Nilai sengaja eksplisit: tambahkan ID baru di akhir kelompoknya,
// jangan menggeser nilai yang ada (SoundBank menyimpan nilai angkanya).
public enum SfxId
{
    None = 0,

    // Bola
    BallRollLoop = 1,
    BallWall = 2,
    BallBumper = 3,
    BallBoost = 4,
    BallFall = 5,
    LifeLost = 6,
    BallFinish = 7,
    BallRespawn = 8,

    // Meja
    TableTrap = 10,
    TableWarning = 11,
    TablePunishLock = 12,
    TablePunishReverse = 13,
    TablePunishEnd = 14,
    TableTiltLoop = 15,

    // Ronde dan match
    RoundWin = 20,
    RoundLose = 21,
    RoundTick = 22,
    RoundTickUrgent = 23,
    RoundStart = 24,
    RoundSwap = 25,
    MatchWin = 30,
    MatchDraw = 31,

    // UI
    UiMove = 40,
    UiConfirm = 41,
    UiBack = 42,
    UiDenied = 43,
    UiPauseOpen = 44,
    UiPauseClose = 45,
    CatLockin = 46,

    // Zona
    ZoneBoostpad = 50,
    ZoneSticky = 51,
    ZoneSlippery = 52,
    ZoneFanLoop = 53,

    // Ambience (level Meja Dapur)
    AmbKitchenLoop = 60,
    AmbTick = 61,
    AmbBubble = 62,
}

public enum MusicId
{
    None = 0,
    Menu = 1,
    Game = 2,
    GameIntense = 3,
}

// Kelompok volume. Master mengalikan semuanya.
public enum SoundBus
{
    Sfx = 0,
    Ui = 1,
    Loop = 2,
    Music = 3,
}
