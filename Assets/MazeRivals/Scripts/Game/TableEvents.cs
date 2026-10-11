using System;

// Bus event meja. Dikirim TableController; didengar TableEventListener di prefab mana pun (HUD, efek, dsb).
public static class TableEvents
{
    public static event Action WarningStarted;
    public static event Action WarningEnded;
    public static event Action<TablePunishment, float> PunishmentStarted;
    public static event Action<TablePunishment> PunishmentEnded;

    public static void RaiseWarningStarted() => WarningStarted?.Invoke();
    public static void RaiseWarningEnded() => WarningEnded?.Invoke();
    public static void RaisePunishmentStarted(TablePunishment type, float duration) => PunishmentStarted?.Invoke(type, duration);
    public static void RaisePunishmentEnded(TablePunishment type) => PunishmentEnded?.Invoke(type);
}
