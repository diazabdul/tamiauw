// Aturan menang match, murni logika (tanpa Unity) supaya mudah diuji.
//
// - Match reguler: roundsPerMatch ronde (peran bertukar tiap ronde).
// - Menang lebih awal: kalau selisih skor lebih besar dari sisa ronde, lawan sudah tidak bisa mengejar.
// - Seri di ujung ronde reguler: DEUCE. Ronde tambahan dimainkan berpasangan (peran tertukar) supaya kedua pemain
//   mendapat peran yang sama. Di ujung tiap pasangan: menang 2-0 = menang match, 1-1 = lanjut pasangan berikut.
// - Batas deuce (maxDeucePairs). Kalau masih seri: waktu finish bola total yang lebih cepat menang; kalau tetap sama, seri.
public enum MatchOutcome { Continue, WinA, WinB, Draw }
public enum MatchReason { None, Regulation, EarlyClinch, Deuce, FinishTime }

public struct MatchDecision
{
    public MatchOutcome outcome;
    public MatchReason reason;

    public bool Over => outcome != MatchOutcome.Continue;
    // null = seri atau belum selesai.
    public bool? PlayerAWon => outcome == MatchOutcome.WinA ? true : outcome == MatchOutcome.WinB ? (bool?)false : null;
}

public static class MatchRules
{
    // roundsPlayed = jumlah ronde yang SUDAH selesai (termasuk ronde yang baru saja berakhir).
    public static MatchDecision Evaluate(int scoreA, int scoreB, int roundsPlayed, int regulation, int maxDeucePairs,
                                         float totalFinishTimeA, float totalFinishTimeB)
    {
        int diff = scoreA - scoreB;

        if (roundsPlayed < regulation)
        {
            int remaining = regulation - roundsPlayed;
            if (diff > remaining) return Win(true, MatchReason.EarlyClinch);
            if (-diff > remaining) return Win(false, MatchReason.EarlyClinch);
            return Continue();
        }

        if (roundsPlayed == regulation)
        {
            if (diff != 0) return Win(diff > 0, MatchReason.Regulation);
            if (maxDeucePairs > 0) return Continue();       // masuk DEUCE
            return Tiebreak(totalFinishTimeA, totalFinishTimeB);
        }

        int extra = roundsPlayed - regulation;
        if (extra % 2 == 1) return Continue();              // di tengah pasangan: belum dinilai
        if (diff != 0) return Win(diff > 0, MatchReason.Deuce);
        if (extra / 2 < maxDeucePairs) return Continue();
        return Tiebreak(totalFinishTimeA, totalFinishTimeB);
    }

    // Ronde ke-round (mulai 1) termasuk ronde deuce?
    public static bool IsDeuceRound(int round, int regulation) => round > regulation;

    // Nomor ronde deuce (1, 2, ...). 0 kalau bukan ronde deuce.
    public static int DeuceNumber(int round, int regulation) => round > regulation ? round - regulation : 0;

    static MatchDecision Continue() => new MatchDecision { outcome = MatchOutcome.Continue };

    static MatchDecision Win(bool a, MatchReason reason) =>
        new MatchDecision { outcome = a ? MatchOutcome.WinA : MatchOutcome.WinB, reason = reason };

    static MatchDecision Tiebreak(float timeA, float timeB)
    {
        bool hasA = timeA > 0f, hasB = timeB > 0f;
        if (hasA && hasB && !Approximately(timeA, timeB)) return Win(timeA < timeB, MatchReason.FinishTime);
        if (hasA && !hasB) return Win(true, MatchReason.FinishTime);
        if (hasB && !hasA) return Win(false, MatchReason.FinishTime);
        return new MatchDecision { outcome = MatchOutcome.Draw };
    }

    static bool Approximately(float a, float b) => System.Math.Abs(a - b) < 0.0005f;
}
