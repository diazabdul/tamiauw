using UnityEditor;
using UnityEngine;

// Tes aturan match tanpa perlu memainkan game: Tools > Maze Rivals > Tes Aturan Match. Hasil di Console.
public static class MatchRulesTests
{
    static int _pass, _fail;

    [MenuItem("Tools/Maze Rivals/Tes Aturan Match", priority = 79)]
    public static void Run()
    {
        _pass = _fail = 0;
        const int R = 4;   // ronde reguler

        // Ronde reguler biasa
        Check("4 ronde, 3-1 -> A menang (reguler)", 3, 1, 4, R, 1, 0, 0, MatchOutcome.WinA, MatchReason.Regulation);
        Check("4 ronde, 1-3 -> B menang (reguler)", 1, 3, 4, R, 1, 0, 0, MatchOutcome.WinB, MatchReason.Regulation);
        Check("4 ronde, 4-0 -> A menang (reguler)", 4, 0, 4, R, 1, 0, 0, MatchOutcome.WinA, MatchReason.Regulation);

        // Menang lebih awal
        Check("ronde 3, 3-0 -> menang awal A", 3, 0, 3, R, 1, 0, 0, MatchOutcome.WinA, MatchReason.EarlyClinch);
        Check("ronde 3, 0-3 -> menang awal B", 0, 3, 3, R, 1, 0, 0, MatchOutcome.WinB, MatchReason.EarlyClinch);
        Check("ronde 3, 2-1 -> lanjut", 2, 1, 3, R, 1, 0, 0, MatchOutcome.Continue, MatchReason.None);
        Check("ronde 3, 2-0 -> menang awal (2 > sisa 1)", 2, 0, 3, R, 1, 0, 0, MatchOutcome.WinA, MatchReason.EarlyClinch);
        Check("ronde 2, 2-0 -> lanjut (selisih 2 = sisa 2)", 2, 0, 2, R, 1, 0, 0, MatchOutcome.Continue, MatchReason.None);
        Check("ronde 1, 1-0 -> lanjut", 1, 0, 1, R, 1, 0, 0, MatchOutcome.Continue, MatchReason.None);
        Check("ronde 2, 1-1 -> lanjut", 1, 1, 2, R, 1, 0, 0, MatchOutcome.Continue, MatchReason.None);

        // Deuce, 1 pasang
        Check("2-2 setelah ronde 4 -> deuce (lanjut)", 2, 2, 4, R, 1, 10, 12, MatchOutcome.Continue, MatchReason.None);
        Check("deuce: ronde 5 selesai 3-2 -> belum dinilai", 3, 2, 5, R, 1, 10, 12, MatchOutcome.Continue, MatchReason.None);
        Check("deuce: ronde 6 selesai 4-2 -> A menang (deuce)", 4, 2, 6, R, 1, 10, 12, MatchOutcome.WinA, MatchReason.Deuce);
        Check("deuce: ronde 6 selesai 2-4 -> B menang (deuce)", 2, 4, 6, R, 1, 10, 12, MatchOutcome.WinB, MatchReason.Deuce);
        Check("deuce: ronde 6 selesai 3-3, A lebih cepat -> A menang (waktu)", 3, 3, 6, R, 1, 20, 30, MatchOutcome.WinA, MatchReason.FinishTime);
        Check("deuce: ronde 6 selesai 3-3, B lebih cepat -> B menang (waktu)", 3, 3, 6, R, 1, 30, 20, MatchOutcome.WinB, MatchReason.FinishTime);
        Check("deuce: 3-3, waktu sama -> seri", 3, 3, 6, R, 1, 20, 20, MatchOutcome.Draw, MatchReason.None);
        Check("deuce: 3-3, tanpa waktu sama sekali -> seri", 3, 3, 6, R, 1, 0, 0, MatchOutcome.Draw, MatchReason.None);
        Check("deuce: 3-3, hanya A punya waktu -> A menang", 3, 3, 6, R, 1, 15, 0, MatchOutcome.WinA, MatchReason.FinishTime);

        // 2 pasang deuce
        Check("2 pasang: 3-3 ronde 6 -> lanjut", 3, 3, 6, R, 2, 20, 30, MatchOutcome.Continue, MatchReason.None);
        Check("2 pasang: ronde 8 selesai 5-3 -> A menang (deuce)", 5, 3, 8, R, 2, 20, 30, MatchOutcome.WinA, MatchReason.Deuce);
        Check("2 pasang: 4-4 ronde 8 -> waktu", 4, 4, 8, R, 2, 40, 30, MatchOutcome.WinB, MatchReason.FinishTime);

        // Deuce dimatikan
        Check("deuce mati: 2-2 ronde 4 -> waktu A", 2, 2, 4, R, 0, 10, 12, MatchOutcome.WinA, MatchReason.FinishTime);
        Check("deuce mati: 2-2 ronde 4 tanpa waktu -> seri", 2, 2, 4, R, 0, 0, 0, MatchOutcome.Draw, MatchReason.None);

        // Nomor ronde deuce
        CheckInt("ronde 5 -> DEUCE 1", MatchRules.DeuceNumber(5, R), 1);
        CheckInt("ronde 6 -> DEUCE 2", MatchRules.DeuceNumber(6, R), 2);
        CheckInt("ronde 4 -> bukan deuce", MatchRules.DeuceNumber(4, R), 0);

        string msg = "Tes Aturan Match: " + _pass + " lolos, " + _fail + " gagal.";
        if (_fail == 0) Debug.Log(msg); else Debug.LogError(msg);
    }

    static void Check(string name, int a, int b, int played, int reg, int pairs, float ta, float tb, MatchOutcome o, MatchReason r)
    {
        var d = MatchRules.Evaluate(a, b, played, reg, pairs, ta, tb);
        bool ok = d.outcome == o && d.reason == r;
        if (ok) _pass++; else { _fail++; Debug.LogError("GAGAL: " + name + " -> dapat " + d.outcome + "/" + d.reason + ", harapan " + o + "/" + r); }
    }

    static void CheckInt(string name, int got, int want)
    {
        if (got == want) _pass++; else { _fail++; Debug.LogError("GAGAL: " + name + " -> dapat " + got + ", harapan " + want); }
    }
}
