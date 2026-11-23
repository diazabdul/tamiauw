using TMPro;
using UnityEngine;

// Layar "Get Ready!" / "Swap Roles!" sebelum tiap ronde: dua kartu peran, info level + ronde + skor.
// Tiap pemain menekan tombolnya sendiri (tombol skill / tombol controller) untuk menyatakan siap; stempel READY muncul,
// dan setelah keduanya siap layar menutup sendiri. Semua animasi memakai waktu nyata (game sedang dibekukan).
public class SwapScreenUI : MonoBehaviour
{
    [SerializeField] TMP_Text title;
    [SerializeField] TMP_Text roundText;
    [SerializeField] RoleCardUI cardA;
    [SerializeField] RoleCardUI cardB;
    [Tooltip("Ikon panah tukar di tengah. Disembunyikan pada ronde pertama (belum ada yang ditukar).")]
    [SerializeField] GameObject swapIcon;

    [Header("Siap per pemain")]
    [Tooltip("Ajakan 'Press [tombol] when ready' di bawah tiap kartu. Hilang setelah pemain itu siap.")]
    [SerializeField] GameObject promptA;
    [SerializeField] GameObject promptB;
    [SerializeField] Keycap keyA;
    [SerializeField] Keycap keyB;
    [Tooltip("Stempel READY! yang muncul di atas kartu.")]
    [SerializeField] RectTransform stampA;
    [SerializeField] RectTransform stampB;

    const float SlideTime = 0.45f;
    const float SlideDistance = 420f;
    const float InputGrace = 0.5f;      // abaikan tekanan tombol yang masih terbawa dari layar sebelumnya
    const float CloseDelay = 0.55f;     // jeda setelah keduanya siap, supaya stempel terlihat

    RectTransform _rtA, _rtB;
    Vector2 _baseA, _baseB;
    bool _basesCaptured;
    float _t;
    bool _readyA, _readyB;
    float _readyAt, _readyBAt;
    float _doneTimer;

    public void Show(bool firstRound, int round, int totalRounds, bool playerAIsTable, PlayerSlot playerA, PlayerSlot playerB,
                     string levelName = null, int scoreA = 0, int scoreB = 0, int deuceRound = 0, int deuceTotal = 0)
    {
        gameObject.SetActive(true);
        CaptureBases();

        if (title != null) title.text = deuceRound == 1 ? "DEUCE!" : firstRound ? "Get Ready!" : "Swap Roles!";
        if (roundText != null)
        {
            string line = deuceRound > 0 ? "DEUCE ROUND " + deuceRound + " OF " + deuceTotal : "ROUND " + round + " OF " + totalRounds;
            if (!string.IsNullOrEmpty(levelName)) line = levelName.ToUpperInvariant() + "   |   " + line;
            if (!firstRound) line += "   |   SCORE " + scoreA + " - " + scoreB;
            roundText.text = line;
        }
        if (swapIcon != null) swapIcon.SetActive(!firstRound);

        if (cardA != null) cardA.Apply(playerA, playerAIsTable, true);
        if (cardB != null) cardB.Apply(playerB, !playerAIsTable, false);

        _t = 0f;
        _readyA = _readyB = false;
        _doneTimer = 0f;
        SetKeyLabel(keyA, true);
        SetKeyLabel(keyB, false);
        if (promptA != null) promptA.SetActive(true);
        if (promptB != null) promptB.SetActive(true);
        if (stampA != null) stampA.gameObject.SetActive(false);
        if (stampB != null) stampB.gameObject.SetActive(false);
        Animate();
    }

    public void Hide() => gameObject.SetActive(false);

    // Dipanggil tiap frame selama layar tampil. True saat kedua pemain sudah siap dan jeda penutup selesai.
    public bool Tick(IMenuInput inputA, IMenuInput inputB)
    {
        _t += Time.unscaledDeltaTime;

        if (_t >= InputGrace)
        {
            if (!_readyA && inputA != null && inputA.ConfirmPressed) MarkReady(true);
            if (!_readyB && inputB != null && inputB.ConfirmPressed) MarkReady(false);
        }
        Animate();

        if (_readyA && _readyB)
        {
            _doneTimer += Time.unscaledDeltaTime;
            return _doneTimer >= CloseDelay;
        }
        return false;
    }

    void MarkReady(bool playerA)
    {
        if (playerA) { _readyA = true; _readyAt = _t; if (promptA != null) promptA.SetActive(false); if (stampA != null) stampA.gameObject.SetActive(true); }
        else { _readyB = true; _readyBAt = _t; if (promptB != null) promptB.SetActive(false); if (stampB != null) stampB.gameObject.SetActive(true); }
        Sfx.Play(SfxId.UiConfirm);
    }

    void CaptureBases()
    {
        if (_basesCaptured) return;
        _rtA = cardA != null ? (RectTransform)cardA.transform : null;
        _rtB = cardB != null ? (RectTransform)cardB.transform : null;
        if (_rtA != null) _baseA = _rtA.anchoredPosition;
        if (_rtB != null) _baseB = _rtB.anchoredPosition;
        _basesCaptured = true;
    }

    static float EaseOutBack(float k)
    {
        k = Mathf.Clamp01(k);
        const float c1 = 1.70158f, c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(k - 1f, 3f) + c1 * Mathf.Pow(k - 1f, 2f);
    }

    void Animate()
    {
        // Kartu meluncur masuk dari kiri dan kanan.
        float slide = 1f - EaseOutBack(_t / SlideTime);
        float offset = Mathf.Max(0f, slide) * SlideDistance;
        if (_rtA != null) _rtA.anchoredPosition = _baseA + new Vector2(-offset, 0f);
        if (_rtB != null) _rtB.anchoredPosition = _baseB + new Vector2(offset, 0f);

        // Judul membal masuk.
        if (title != null) title.rectTransform.localScale = Vector3.one * Mathf.LerpUnclamped(0.6f, 1f, EaseOutBack(_t / 0.4f));

        // Ajakan berdenyut pelan; stempel membal masuk dengan sedikit miring.
        float pulse = 1f + 0.06f * Mathf.Sin(_t * 6f);
        if (promptA != null && promptA.activeSelf) promptA.transform.localScale = Vector3.one * pulse;
        if (promptB != null && promptB.activeSelf) promptB.transform.localScale = Vector3.one * pulse;
        AnimateStamp(stampA, _readyA, _t - _readyAt, -7f);
        AnimateStamp(stampB, _readyB, _t - _readyBAt, 7f);
    }

    static void AnimateStamp(RectTransform stamp, bool ready, float age, float tilt)
    {
        if (stamp == null || !ready) return;
        float k = EaseOutBack(age / 0.3f);
        stamp.localScale = Vector3.one * Mathf.LerpUnclamped(2.4f, 1f, k);
        stamp.localRotation = Quaternion.Euler(0f, 0f, tilt);
    }

    static void SetKeyLabel(Keycap cap, bool playerA)
    {
        if (cap == null) return;
        InputProvider provider = InputProvider.Instance;
        PlayerDevice device = provider != null ? provider.GetDevice(playerA) : PlayerDevice.Keyboard;
        if (device != PlayerDevice.Keyboard) { cap.SetText("Button"); return; }
        KeyboardPlayerInput kb = provider != null ? provider.GetKeyboard(playerA) : null;
        KeyCode key = kb != null ? kb.SkillKey : (playerA ? KeyCode.Q : KeyCode.RightShift);
        cap.SetText(ControlsHintUI.KeyName(key));
    }
}
