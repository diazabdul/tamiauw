using System;

// Bus event kecil dari RoundManager untuk kucing panggung (TableCatPresenter) dan efek visual lain.
public static class CatStageEvents
{
    // true = Pemain A sedang jadi Meja. Dikirim saat ronde dimulai.
    public static event Action<bool> RoundStarted;
    // true = Meja menang ronde (bola gagal), false = Bola sampai finish.
    public static event Action<bool> RoundEnded;
    // Bola jatuh tapi masih punya nyawa.
    public static event Action BallFell;

    public static void RaiseRoundStarted(bool playerAIsTable) => RoundStarted?.Invoke(playerAIsTable);
    public static void RaiseRoundEnded(bool tableWon) => RoundEnded?.Invoke(tableWon);
    public static void RaiseBallFell() => BallFell?.Invoke();
}
