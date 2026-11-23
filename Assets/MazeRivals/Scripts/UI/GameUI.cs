using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

// HUD in-game. Semua referensi bersifat opsional: elemen yang tidak ada di prefab HUD dilewati.
// Peran bukan karakter: TABLE (punya meter tahan-kemiringan dan skill Trap) dan BALL (punya hati dan skill Boost).
public class GameUI : MonoBehaviour
{
    [Header("Top bar")]
    [SerializeField] TMP_Text roundText;
    [SerializeField] TMP_Text timerText;
    [SerializeField] TMP_Text scoreText;
    [SerializeField] TMP_Text scoreAText;
    [SerializeField] TMP_Text scoreBText;
    [SerializeField] TMP_Text livesText;

    [Header("Player A - panel")]
    [SerializeField] GameObject playerAPanel;
    [SerializeField] TMP_Text playerANickname;
    [SerializeField] TMP_Text playerARoleText;
    [SerializeField] Image playerARoleIcon;
    [SerializeField] Image playerAPortrait;
    [Tooltip("Lingkaran di belakang potret. Diwarnai aksen kucing.")]
    [SerializeField] Image playerAPortraitDisc;
    [Tooltip("Elemen yang diwarnai aksen kucing pemain A (plat nama, chip skor, dsb).")]
    [SerializeField] Graphic[] playerAAccentTargets;

    [Header("Player A - peran")]
    [FormerlySerializedAs("miawObjectUIplayerA")]
    [SerializeField] GameObject tableWidgetPlayerA;
    [FormerlySerializedAs("tamyObjectUIplayerA")]
    [SerializeField] GameObject ballWidgetPlayerA;
    [FormerlySerializedAs("tamyHearthplayerA")]
    [FormerlySerializedAs("tammyHearthplayerA")]
    [SerializeField] Image[] heartsPlayerA;
    [FormerlySerializedAs("miawFillableBarplayerA")]
    [SerializeField] Image holdBarPlayerA;
    [SerializeField] TMP_Text holdLabelPlayerA;
    [SerializeField] GameObject holdWarningIconPlayerA;

    [Header("Player A - skill")]
    [SerializeField] Image skillFramePlayerA;
    [SerializeField] Image skillIconPlayerA;
    [Tooltip("Image bertipe Filled > Radial 360, Origin Top, Clockwise mati.")]
    [SerializeField] Image skillCooldownPlayerA;
    [SerializeField] TMP_Text skillLabelPlayerA;
    [SerializeField] TMP_Text skillStatusPlayerA;

    [Header("Player B - panel")]
    [SerializeField] GameObject playerBPanel;
    [SerializeField] TMP_Text playerBNickname;
    [SerializeField] TMP_Text playerBRoleText;
    [SerializeField] Image playerBRoleIcon;
    [SerializeField] Image playerBPortrait;
    [SerializeField] Image playerBPortraitDisc;
    [SerializeField] Graphic[] playerBAccentTargets;

    [Header("Player B - peran")]
    [FormerlySerializedAs("miawObjectUIplayerB")]
    [SerializeField] GameObject tableWidgetPlayerB;
    [FormerlySerializedAs("tamyObjectUIplayerB")]
    [SerializeField] GameObject ballWidgetPlayerB;
    [FormerlySerializedAs("tamyHearthplayerB")]
    [FormerlySerializedAs("tammyHearthplayerB")]
    [SerializeField] Image[] heartsPlayerB;
    [FormerlySerializedAs("miawFillableBarplayerB")]
    [SerializeField] Image holdBarPlayerB;
    [SerializeField] TMP_Text holdLabelPlayerB;
    [SerializeField] GameObject holdWarningIconPlayerB;

    [Header("Player B - skill")]
    [SerializeField] Image skillFramePlayerB;
    [SerializeField] Image skillIconPlayerB;
    [SerializeField] Image skillCooldownPlayerB;
    [SerializeField] TMP_Text skillLabelPlayerB;
    [SerializeField] TMP_Text skillStatusPlayerB;

    [Header("Petunjuk kontrol")]
    [SerializeField] ControlsHintUI controlsHintPlayerA;
    [SerializeField] ControlsHintUI controlsHintPlayerB;

    [Header("Sprite bersama")]
    [SerializeField] Sprite roleIconTable;
    [SerializeField] Sprite roleIconBall;
    [SerializeField] Sprite skillIconTrap;
    [SerializeField] Sprite skillIconBoost;

    [Header("Peredupan saat hukuman")]
    [Tooltip("Image layar penuh di ATAS HUD dan di BAWAH banner hukuman.")]
    [SerializeField] Image dimOverlay;
    [SerializeField] float dimDuration = 1.1f;
    [Range(0f, 1f)]
    [SerializeField] float dimAlpha = 0.45f;

    [Header("Other UI")]
    [SerializeField] SwapScreenUI swapScreen;
    [SerializeField] MatchResultsUI matchResultsScreen;
    [SerializeField] PauseMenuUI pauseMenu;
    [SerializeField] TMP_Text trapCooldownText;
    [SerializeField] TMP_Text boostCooldownText;

    const string TableRoleName = "TABLE";
    const string BallRoleName = "BALL";

    static readonly Color Success = new Color32(0x2E, 0xD3, 0xA6, 0xFF);
    static readonly Color Danger = new Color32(0xFF, 0x3B, 0x3B, 0xFF);
    static readonly Color Disabled = new Color32(0xBD, 0xB3, 0xC9, 0xFF);
    static readonly Color Secondary = new Color32(0x6F, 0x5F, 0x86, 0xFF);

    bool _playerAIsTable = true;
    bool _defaultsCaptured;
    string _defaultNicknameA = "";
    string _defaultNicknameB = "";

    CatDefinition _catA;
    CatDefinition _catB;
    Color _accentA = Color.white;
    Color _accentB = Color.white;
    readonly CatExpression[] _expression = new CatExpression[2];
    readonly Coroutine[] _flash = new Coroutine[2];
    Coroutine _dimRoutine;

    void OnEnable()
    {
        TableEvents.WarningStarted += OnWarningStarted;
        TableEvents.WarningEnded += OnWarningEnded;
        TableEvents.PunishmentStarted += OnPunishmentStarted;
        TableEvents.PunishmentEnded += OnPunishmentEnded;
    }

    void OnDisable()
    {
        TableEvents.WarningStarted -= OnWarningStarted;
        TableEvents.WarningEnded -= OnWarningEnded;
        TableEvents.PunishmentStarted -= OnPunishmentStarted;
        TableEvents.PunishmentEnded -= OnPunishmentEnded;

        _flash[0] = _flash[1] = null;
        _dimRoutine = null;
        if (dimOverlay != null) dimOverlay.gameObject.SetActive(false);
    }

    // ================================================================
    // Top bar
    // ================================================================

    public void UpdateRound(int current, int total)
    {
        // Ronde setelah ronde reguler adalah DEUCE.
        SetText(roundText, current > total ? "DEUCE " + (current - total) : "ROUND " + current + "/" + total);
    }

    public void UpdateTimer(float seconds)
    {
        int s = Mathf.CeilToInt(seconds);
        SetText(timerText, s.ToString());
        SetColor(timerText, s <= 10 ? Danger : Color.black);
    }

    public void UpdateScore(int scoreA, int scoreB)
    {
        SetText(scoreAText, scoreA.ToString());
        SetText(scoreBText, scoreB.ToString());
        SetText(scoreText, "Player A: " + scoreA + "  |  Player B: " + scoreB);
    }

    public void UpdateLives(int remaining)
    {
        SetText(livesText, "Lives: " + remaining);
        SetColor(livesText, remaining <= 1 ? Danger : Color.white);

        // Hati milik pemain yang sedang jadi bola; Image dimatikan (bukan objeknya) agar posisi tidak bergeser.
        Image[] hearts = _playerAIsTable ? heartsPlayerB : heartsPlayerA;
        if (hearts == null) return;

        if (remaining > hearts.Length)
            Debug.LogWarning("Lives (" + remaining + ") exceed the hearts in the HUD (" + hearts.Length + ").");

        for (int i = 0; i < hearts.Length; i++)
            if (hearts[i] != null) hearts[i].enabled = i < remaining;
    }

    // ================================================================
    // Identitas pemain (nickname, kucing, aksen, potret)
    // ================================================================

    // Nickname kosong/null mengembalikan nilai default dari prefab.
    public void SetNicknames(string playerA, string playerB)
    {
        EnsureDefaults();
        SetText(playerANickname, string.IsNullOrWhiteSpace(playerA) ? _defaultNicknameA : playerA.Trim());
        SetText(playerBNickname, string.IsNullOrWhiteSpace(playerB) ? _defaultNicknameB : playerB.Trim());
    }

    public void ApplyIdentity(PlayerSlot playerA, PlayerSlot playerB)
    {
        SetNicknames(playerA != null ? playerA.nickname : null, playerB != null ? playerB.nickname : null);

        _catA = playerA != null ? playerA.cat : null;
        _catB = playerB != null ? playerB.cat : null;
        _accentA = _catA != null ? _catA.accentColor : Color.white;
        _accentB = _catB != null ? _catB.accentColor : Color.white;

        ApplyAccent(playerAPortraitDisc, playerAAccentTargets, _accentA);
        ApplyAccent(playerBPortraitDisc, playerBAccentTargets, _accentB);

        CancelFlash(0);
        CancelFlash(1);
        SetExpression(true, CatExpression.Normal);
        SetExpression(false, CatExpression.Normal);
    }

    static void ApplyAccent(Image disc, Graphic[] targets, Color color)
    {
        if (disc != null) disc.color = color;
        if (targets == null) return;
        foreach (var g in targets)
            if (g != null) g.color = color;
    }

    public void SetExpression(bool playerA, CatExpression expression)
    {
        _expression[playerA ? 0 : 1] = expression;

        CatDefinition cat = playerA ? _catA : _catB;
        Image portrait = playerA ? playerAPortrait : playerBPortrait;
        if (portrait == null || cat == null) return;

        Sprite sprite = cat.Portrait(expression);
        if (sprite == null) return;
        portrait.sprite = sprite;
        portrait.enabled = true;
    }

    // Ekspresi sementara; kembali ke normal setelah beberapa detik (waktu nyata).
    public void FlashExpression(bool playerA, CatExpression expression, float seconds)
    {
        int i = playerA ? 0 : 1;
        CancelFlash(i);
        SetExpression(playerA, expression);
        if (isActiveAndEnabled)
            _flash[i] = StartCoroutine(FlashRoutine(playerA, seconds));
    }

    IEnumerator FlashRoutine(bool playerA, float seconds)
    {
        yield return new WaitForSecondsRealtime(seconds);
        _flash[playerA ? 0 : 1] = null;
        SetExpression(playerA, CatExpression.Normal);
    }

    void CancelFlash(int i)
    {
        if (_flash[i] != null) StopCoroutine(_flash[i]);
        _flash[i] = null;
    }

    // Pemenang ronde senang, yang kalah panik.
    public void ShowRoundOutcome(bool playerAWon)
    {
        CancelFlash(0);
        CancelFlash(1);
        SetExpression(true, playerAWon ? CatExpression.Happy : CatExpression.Panic);
        SetExpression(false, playerAWon ? CatExpression.Panic : CatExpression.Happy);

        // Pemenang meong senang, lawan meong panik (berurutan, supaya tidak menumpuk).
        CatDefinition winner = playerAWon ? _catA : _catB;
        CatDefinition loser = playerAWon ? _catB : _catA;
        if (winner != null) Sfx.PlayVoice(winner.voiceHappy, 0.4f);
        if (loser != null) Sfx.PlayVoice(loser.voicePanic, 0.9f);
    }

    void EnsureDefaults()
    {
        if (_defaultsCaptured) return;
        _defaultsCaptured = true;
        _defaultNicknameA = playerANickname != null ? playerANickname.text : "";
        _defaultNicknameB = playerBNickname != null ? playerBNickname.text : "";
    }

    // ================================================================
    // Peran
    // ================================================================

    public void UpdatePlayerPanels(bool playerAIsTable)
    {
        EnsureDefaults();
        _playerAIsTable = playerAIsTable;

        SetText(playerARoleText, playerAIsTable ? TableRoleName : BallRoleName);
        SetText(playerBRoleText, playerAIsTable ? BallRoleName : TableRoleName);
        SetSprite(playerARoleIcon, playerAIsTable ? roleIconTable : roleIconBall);
        SetSprite(playerBRoleIcon, playerAIsTable ? roleIconBall : roleIconTable);

        SetActive(tableWidgetPlayerA, playerAIsTable);
        SetActive(ballWidgetPlayerA, !playerAIsTable);
        SetActive(tableWidgetPlayerB, !playerAIsTable);
        SetActive(ballWidgetPlayerB, playerAIsTable);

        if (holdBarPlayerA != null) holdBarPlayerA.fillAmount = 0f;
        if (holdBarPlayerB != null) holdBarPlayerB.fillAmount = 0f;
        SetMeterState("HOLD", false);

        if (controlsHintPlayerA != null) controlsHintPlayerA.Apply(true, playerAIsTable);
        if (controlsHintPlayerB != null) controlsHintPlayerB.Apply(false, !playerAIsTable);

        ApplySkillVisibility();

        // Skill: meja memakai Trap, bola memakai Boost.
        SetSkillIdentity(true, playerAIsTable ? skillIconTrap : skillIconBoost, playerAIsTable ? "TRAP" : "BOOST");
        SetSkillIdentity(false, playerAIsTable ? skillIconBoost : skillIconTrap, playerAIsTable ? "BOOST" : "TRAP");
    }

    // Bar meja milik pemain yang sedang jadi meja. 0 = segar, 1 = penuh.
    public void UpdateTiltMeter(float value)
    {
        Image bar = _playerAIsTable ? holdBarPlayerA : holdBarPlayerB;
        if (bar != null) bar.fillAmount = Mathf.Clamp01(value);
    }

    // ================================================================
    // Status meter dan hukuman (didengar langsung dari TableEvents)
    // ================================================================

    // Peringatan: label tetap "HOLD", grup ikon ⚠ + "let go!" muncul di sampingnya.
    void OnWarningStarted() => SetMeterState("HOLD", true);
    void OnWarningEnded() => SetMeterState("HOLD", false);

    void OnPunishmentStarted(TablePunishment type, float duration)
    {
        SetMeterState("PUNISHED", false);
        FlashExpression(_playerAIsTable, CatExpression.Panic, duration);

        if (dimOverlay != null && isActiveAndEnabled)
        {
            if (_dimRoutine != null) StopCoroutine(_dimRoutine);
            _dimRoutine = StartCoroutine(DimRoutine());
        }
    }

    void OnPunishmentEnded(TablePunishment type) => SetMeterState("HOLD", false);

    void SetMeterState(string label, bool warning)
    {
        SetText(holdLabelPlayerA, label);
        SetText(holdLabelPlayerB, label);
        SetActive(holdWarningIconPlayerA, warning);
        SetActive(holdWarningIconPlayerB, warning);
    }

    IEnumerator DimRoutine()
    {
        const float fadeIn = 0.12f;
        const float fadeOut = 0.25f;
        float hold = Mathf.Max(0f, dimDuration - fadeIn - fadeOut);

        dimOverlay.gameObject.SetActive(true);
        yield return Fade(0f, dimAlpha, fadeIn);
        yield return new WaitForSecondsRealtime(hold);
        yield return Fade(dimAlpha, 0f, fadeOut);

        dimOverlay.gameObject.SetActive(false);
        _dimRoutine = null;
    }

    IEnumerator Fade(float from, float to, float duration)
    {
        for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
        {
            SetAlpha(dimOverlay, Mathf.Lerp(from, to, t / duration));
            yield return null;
        }
        SetAlpha(dimOverlay, to);
    }

    // ================================================================
    // Skill
    // ================================================================

    public void UpdateTrapCooldown(float remaining, float total)
    {
        bool ready = remaining <= 0f;
        SetText(trapCooldownText, ready ? "TRAP: READY" : "TRAP: " + remaining.ToString("F1") + "s");
        SetColor(trapCooldownText, ready ? Success : Color.yellow);
        UpdateSkillWidget(_playerAIsTable, remaining, total);
    }

    public void UpdateBoostCooldown(float remaining, float total)
    {
        bool ready = remaining <= 0f;
        SetText(boostCooldownText, ready ? "BOOST: READY" : "BOOST: " + remaining.ToString("F1") + "s");
        SetColor(boostCooldownText, ready ? Success : Color.yellow);
        UpdateSkillWidget(!_playerAIsTable, remaining, total);
    }

    // Level tanpa skill: sembunyikan semua widget "Skill" di HUD; level dengan skill: tampilkan lagi.
    void ApplySkillVisibility()
    {
        foreach (Transform t in GetComponentsInChildren<Transform>(true))
            if (t != null && t.name == "Skill") t.gameObject.SetActive(SkillRules.Enabled);
    }

    void SetSkillIdentity(bool playerA, Sprite icon, string label)
    {
        SetSprite(playerA ? skillIconPlayerA : skillIconPlayerB, icon);
        SetText(playerA ? skillLabelPlayerA : skillLabelPlayerB, label);
    }

    void UpdateSkillWidget(bool playerA, float remaining, float total)
    {
        bool ready = remaining <= 0f;
        Image radial = playerA ? skillCooldownPlayerA : skillCooldownPlayerB;
        Image frame = playerA ? skillFramePlayerA : skillFramePlayerB;
        TMP_Text status = playerA ? skillStatusPlayerA : skillStatusPlayerB;

        if (radial != null) radial.fillAmount = ready || total <= 0f ? 0f : Mathf.Clamp01(remaining / total);
        if (frame != null) frame.color = ready ? (playerA ? _accentA : _accentB) : Disabled;
        if (status != null)
        {
            status.text = ready ? "READY" : remaining.ToString("F1") + "s";
            status.color = ready ? Success : Secondary;
        }
    }

    // ================================================================
    // Layar penuh: Swap Roles dan Match Results
    // ================================================================

    public void ShowSwapScreen(bool firstRound, int round, int totalRounds, bool playerAIsTable, PlayerSlot playerA, PlayerSlot playerB,
                               string levelName = null, int scoreA = 0, int scoreB = 0, int deuceRound = 0, int deuceTotal = 0)
    {
        if (matchResultsScreen != null) matchResultsScreen.Hide();
        if (swapScreen != null) swapScreen.Show(firstRound, round, totalRounds, playerAIsTable, playerA, playerB, levelName, scoreA, scoreB, deuceRound, deuceTotal);
    }

    public void ShowMatchResults(PlayerSlot playerA, PlayerSlot playerB, int scoreA, int scoreB,
        float bestFinishA, float bestFinishB, bool? playerAWon, MatchReason reason = MatchReason.None)
    {
        if (swapScreen != null) swapScreen.Hide();
        if (matchResultsScreen != null)
            matchResultsScreen.Show(playerA, playerB, scoreA, scoreB, bestFinishA, bestFinishB, playerAWon, reason);
    }

    public PauseMenuUI PauseMenu => pauseMenu;

    // Memudarkan seluruh HUD (selain layar penuh dan menu jeda), dipakai saat selebrasi. 1 = tampil penuh.
    readonly System.Collections.Generic.Dictionary<Transform, CanvasGroup> _hudGroups = new System.Collections.Generic.Dictionary<Transform, CanvasGroup>();

    public void SetHudAlpha(float alpha)
    {
        foreach (Transform child in transform)
        {
            if (IsScreen(child.gameObject)) continue;
            if (!_hudGroups.TryGetValue(child, out CanvasGroup g) || g == null)
            {
                g = child.GetComponent<CanvasGroup>();
                if (g == null) g = child.gameObject.AddComponent<CanvasGroup>();
                _hudGroups[child] = g;
            }
            g.alpha = alpha;
        }
    }

    bool IsScreen(GameObject go) =>
        (swapScreen != null && go == swapScreen.gameObject) ||
        (matchResultsScreen != null && go == matchResultsScreen.gameObject) ||
        (pauseMenu != null && go == pauseMenu.gameObject) ||
        (dimOverlay != null && go == dimOverlay.gameObject);

    // Dipanggil tiap frame di layar peran. True kalau kedua pemain sudah siap.
    public bool TickSwapScreen(IMenuInput inputA, IMenuInput inputB) => swapScreen != null ? swapScreen.Tick(inputA, inputB) : true;

    public void HideAll()
    {
        SetHudAlpha(1f);
        if (pauseMenu != null) pauseMenu.Close();
        if (swapScreen != null) swapScreen.Hide();
        if (matchResultsScreen != null) matchResultsScreen.Hide();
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

    static void SetSprite(Image image, Sprite sprite)
    {
        if (image == null || sprite == null) return;
        image.sprite = sprite;
        image.enabled = true;
    }

    static void SetAlpha(Image image, float alpha)
    {
        Color c = image.color;
        c.a = alpha;
        image.color = c;
    }
}
