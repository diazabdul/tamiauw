#if UNITY_EDITOR || DEVELOPMENT_BUILD
using UnityEngine;

// Panel uji aturan match (hanya di editor dan development build). Buka/tutup dengan F9.
// Memungkinkan melompat ke skor tertentu dan memenangkan ronde tanpa memainkan match sampai selesai.
public class MatchDebugPanel : MonoBehaviour
{
    bool _open;
    Rect _rect = new Rect(20, 20, 380, 520);
    RoundManager _rm;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (FindObjectOfType<MatchDebugPanel>() != null) return;
        var go = new GameObject("MatchDebugPanel");
        DontDestroyOnLoad(go);
        go.AddComponent<MatchDebugPanel>();
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.F9)) _open = !_open;
    }

    void OnGUI()
    {
        if (!_open) return;
        if (_rm == null) _rm = FindObjectOfType<RoundManager>();
        _rect = GUILayout.Window(9009, _rect, Draw, "DEBUG MATCH (F9)");
    }

    void Draw(int id)
    {
        if (_rm == null) { GUILayout.Label("RoundManager tidak ditemukan (masuk level dulu)."); GUI.DragWindow(); return; }

        var score = _rm.DebugScore;
        int reg = _rm.DebugRegulation;
        int played = _rm.DebugRoundsPlayed;
        GUILayout.Label("State: " + _rm.DebugState + "   Ronde selesai: " + played + " / " + reg + "  (deuce " + _rm.DebugDeucePairs + " pasang)");
        GUILayout.Label("Skor A " + score.ScoreA + " - " + score.ScoreB + " B     Waktu total A/B: " + score.TotalFinishTimeA.ToString("F1") + " / " + score.TotalFinishTimeB.ToString("F1"));
        var d = MatchRules.Evaluate(score.ScoreA, score.ScoreB, played, reg, _rm.DebugDeucePairs, score.TotalFinishTimeA, score.TotalFinishTimeB);
        GUILayout.Label("Penilaian saat ini: " + d.outcome + (d.reason != MatchReason.None ? " (" + d.reason + ")" : ""));

        GUILayout.Label("Loop aktif: " + (AudioManager.Instance != null ? AudioManager.Instance.DebugActiveLoops() : "-"));
        GUILayout.Space(6);
        GUILayout.Label("Ronde berjalan");
        GUILayout.BeginHorizontal();
        if (GUILayout.Button("Lewati layar peran")) _rm.DebugSkipSwapScreen();
        if (GUILayout.Button("A menang ronde")) _rm.DebugForceRoundWin(true);
        if (GUILayout.Button("B menang ronde")) _rm.DebugForceRoundWin(false);
        GUILayout.EndHorizontal();
        GUILayout.BeginHorizontal();
        if (GUILayout.Button("Selebrasi ronde")) _rm.DebugPreviewCelebration(false);
        if (GUILayout.Button("Selebrasi match")) _rm.DebugPreviewCelebration(true);
        GUILayout.EndHorizontal();

        GUILayout.Space(6);
        GUILayout.Label("Lompat ke kondisi (ronde terakhir baru selesai)");
        Preset("Menang telak 3-0 (ronde 3) -> menang awal", 3, 0, 3, 0, 0);
        Preset("Reguler 3-1 (ronde 4) -> A menang", 3, 1, 4, 0, 0);
        Preset("Tinggal 1 ronde, A unggul 2-1 (ronde 3) -> lanjut", 2, 1, 3, 0, 0);
        Preset("Seri 2-2 (ronde 4) -> DEUCE", 2, 2, 4, 20f, 24f);
        Preset("Deuce selesai 4-2 (ronde 6) -> A menang", 4, 2, 6, 40f, 44f);
        Preset("Deuce selesai 2-4 (ronde 6) -> B menang", 2, 4, 6, 44f, 40f);
        Preset("Deuce 3-3 (ronde 6), A lebih cepat -> waktu", 3, 3, 6, 30f, 36f);
        Preset("Deuce 3-3 (ronde 6), waktu sama -> seri", 3, 3, 6, 0f, 0f);

        GUI.DragWindow();
    }

    void Preset(string label, int a, int b, int played, float ta, float tb)
    {
        if (GUILayout.Button(label)) _rm.DebugApplyState(a, b, played, ta, tb);
    }
}
#endif
