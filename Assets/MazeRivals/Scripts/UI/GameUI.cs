using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

// HUD in-game. Semua referensi bersifat opsional: elemen yang tidak ada di prefab HUD dilewati.
public class GameUI : MonoBehaviour
{
    [SerializeField] TMP_Text roundText;
    [SerializeField] TMP_Text timerText;
    [SerializeField] TMP_Text scoreText;
    [SerializeField] TMP_Text livesText;
    [Header("Player A Panels")]
    [SerializeField] GameObject playerAPanel;
    [SerializeField] TMP_Text playerANickname;
    [SerializeField] TMP_Text playerARoleText;
    [Header("Player A Role")]
    [SerializeField] GameObject miawObjectUIplayerA;
    [SerializeField] GameObject tamyObjectUIplayerA;
    [FormerlySerializedAs("tammyHearthplayerA")]
    [SerializeField] Image[] tamyHearthplayerA;
    [SerializeField] Image miawFillableBarplayerA;
    [Header("Player B Panels")]
    [SerializeField] GameObject playerBPanel;
    [SerializeField] TMP_Text playerBNickname;
    [SerializeField] TMP_Text playerBRoleText;
    [Header("Player B Role")]
    [SerializeField] GameObject miawObjectUIplayerB;
    [SerializeField] GameObject tamyObjectUIplayerB;
    [FormerlySerializedAs("tammyHearthplayerB")]
    [SerializeField] Image[] tamyHearthplayerB;
    [SerializeField] Image miawFillableBarplayerB;
    [Header("Other UI")]
    [SerializeField] GameObject swapPanel;
    [SerializeField] TMP_Text swapText;
    [SerializeField] GameObject matchEndPanel;
    [SerializeField] TMP_Text matchEndText;
    [SerializeField] TMP_Text trapCooldownText;
    [SerializeField] TMP_Text boostCooldownText;

    // Miauw = pemegang meja (punya bar), Tamy = bola (punya nyawa/hati).
    const string TableRoleName = "Miauw";
    const string BallRoleName = "Tamy";

    bool _playerAIsTable = true;
    bool _defaultsCaptured;
    string _defaultNicknameA = "";
    string _defaultNicknameB = "";

    public void UpdateRound(int current, int total)
    {
        SetText(roundText, "Ronde " + current + "/" + total);
    }

    public void UpdateTimer(float seconds)
    {
        int s = Mathf.CeilToInt(seconds);
        SetText(timerText, s.ToString());
        SetColor(timerText, s <= 10 ? Color.red : Color.white);
    }

    public void UpdateScore(int scoreA, int scoreB)
    {
        SetText(scoreText, "Pemain A: " + scoreA + "  |  Pemain B: " + scoreB);
    }

    public void UpdateLives(int remaining)
    {
        SetText(livesText, "Nyawa Tamy: " + remaining);
        SetColor(livesText, remaining <= 1 ? Color.red : Color.white);

        // Hati milik pemain yang sedang jadi bola; Image dimatikan (bukan objeknya) agar posisi tidak bergeser.
        Image[] hearts = _playerAIsTable ? tamyHearthplayerB : tamyHearthplayerA;
        if (hearts == null) return;

        if (remaining > hearts.Length)
            Debug.LogWarning("Nyawa (" + remaining + ") lebih banyak dari jumlah hati di HUD (" + hearts.Length + ").");

        for (int i = 0; i < hearts.Length; i++)
            if (hearts[i] != null) hearts[i].enabled = i < remaining;
    }

    // Bar meja milik pemain yang sedang jadi meja. 0 = segar, 1 = penuh.
    public void UpdateTiltMeter(float value)
    {
        Image bar = _playerAIsTable ? miawFillableBarplayerA : miawFillableBarplayerB;
        if (bar != null) bar.fillAmount = Mathf.Clamp01(value);
    }

    // Nickname kosong/null mengembalikan nilai default dari prefab.
    public void SetNicknames(string playerA, string playerB)
    {
        EnsureDefaults();
        SetText(playerANickname, string.IsNullOrWhiteSpace(playerA) ? _defaultNicknameA : playerA.Trim());
        SetText(playerBNickname, string.IsNullOrWhiteSpace(playerB) ? _defaultNicknameB : playerB.Trim());
    }

    void EnsureDefaults()
    {
        if (_defaultsCaptured) return;
        _defaultsCaptured = true;
        _defaultNicknameA = playerANickname != null ? playerANickname.text : "";
        _defaultNicknameB = playerBNickname != null ? playerBNickname.text : "";
    }

    public void UpdatePlayerPanels(bool playerAIsTable)
    {
        EnsureDefaults();
        _playerAIsTable = playerAIsTable;

        SetText(playerARoleText, playerAIsTable ? TableRoleName : BallRoleName);
        SetText(playerBRoleText, playerAIsTable ? BallRoleName : TableRoleName);

        SetActive(miawObjectUIplayerA, playerAIsTable);
        SetActive(tamyObjectUIplayerA, !playerAIsTable);
        SetActive(miawObjectUIplayerB, !playerAIsTable);
        SetActive(tamyObjectUIplayerB, playerAIsTable);

        if (miawFillableBarplayerA != null) miawFillableBarplayerA.fillAmount = 0f;
        if (miawFillableBarplayerB != null) miawFillableBarplayerB.fillAmount = 0f;
    }

    public void UpdateTrapCooldown(float remaining)
    {
        if (remaining <= 0f)
        {
            SetText(trapCooldownText, "TRAP: Siap");
            SetColor(trapCooldownText, Color.green);
        }
        else
        {
            SetText(trapCooldownText, "TRAP: " + remaining.ToString("F1") + "s");
            SetColor(trapCooldownText, Color.yellow);
        }
    }

    public void UpdateBoostCooldown(float remaining)
    {
        if (remaining <= 0f)
        {
            SetText(boostCooldownText, "BOOST: Siap");
            SetColor(boostCooldownText, Color.green);
        }
        else
        {
            SetText(boostCooldownText, "BOOST: " + remaining.ToString("F1") + "s");
            SetColor(boostCooldownText, Color.yellow);
        }
    }

    public void ShowSwapScreen(string message)
    {
        SetActive(swapPanel, true);
        SetText(swapText, message + "\n\nTekan SPACE untuk lanjut");
        SetActive(matchEndPanel, false);
    }

    public void ShowMatchEnd(string result)
    {
        SetActive(matchEndPanel, true);
        SetText(matchEndText, result);
    }

    public void HideAll()
    {
        SetActive(swapPanel, false);
        SetActive(matchEndPanel, false);
    }

    static void SetText(TMP_Text t, string s)
    {
        if (t != null) t.text = s;
    }

    static void SetColor(TMP_Text t, Color c)
    {
        if (t != null) t.color = c;
    }

    static void SetActive(GameObject go, bool active)
    {
        if (go != null) go.SetActive(active);
    }
}
