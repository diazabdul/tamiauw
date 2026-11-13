using System.Collections;
using System.IO;
using DG.Tweening;
using MoreMountains.Feedbacks;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Demo Knowledge Sharing: tiga momen Maze Rivals, masing-masing dalam tiga mode
// (polos, DOTween saja, DOTween + Feel). Dipasang otomatis oleh Tools > Knowledge Sharing > Build Demo Scene.
//
// Auto Record = true : tekan Play, semua momen direkam jadi PNG per frame ke folder <proyek>/KnowledgeSharingCaptures.
// Auto Record = false: kontrol manual untuk OBS. 1/2/3 = mode, Q/W/E = momen, Space = putar ulang.
public class KSDemoDirector : MonoBehaviour
{
    public enum Mode { Polos = 0, DOTween = 1, DOTweenFeel = 2 }
    public enum Moment { Nyawa = 0, Menang = 1, Hukuman = 2 }

    [Header("Rekam otomatis")]
    public bool autoRecord = true;
    public int frameRate = 30;
    public float momentDuration = 3.4f;
    public string outputFolder = "KnowledgeSharingCaptures";

    [Header("Label")]
    public Image modeBadge;
    public TMP_Text modeLabel;
    public TMP_Text momentLabel;
    public TMP_Text hintLabel;

    [Header("Momen 1: Nyawa berkurang")]
    public GameObject heartsGroup;
    public RectTransform[] hearts;
    public Image[] heartImages;
    public MMF_Player lifeLostFeedback;

    [Header("Momen 2: Bola masuk finish")]
    public GameObject winGroup;
    public RectTransform winPanel;
    public RectTransform trophy;
    public MMF_Player winFeedback;

    [Header("Momen 3: Hukuman meja")]
    public GameObject punishGroup;
    public RectTransform banner;
    public CanvasGroup bannerGroup;
    public Image barFill;
    public MMF_Player punishFeedback;

    [Header("Warna")]
    public Color barNormalColor = new Color(0.957f, 0.941f, 0.98f);
    public Color barLockColor = new Color(0.45f, 0.6f, 0.85f);

    static readonly string[] ModeTexts = { "A · POLOS", "B · DOTWEEN", "C · DOTWEEN + FEEL" };
    static readonly string[] MomentTexts = { "Nyawa berkurang", "Bola masuk finish", "Hukuman meja aktif" };
    static readonly Color[] ModeColors =
    {
        new Color(0.79f, 0.75f, 0.85f),   // abu ungu
        new Color(1f, 0.54f, 0.12f),      // oranye DOTween
        new Color(0.18f, 0.77f, 0.91f),   // cyan Feel
    };

    Mode _mode = Mode.DOTweenFeel;
    Moment _moment = Moment.Nyawa;
    Coroutine _playing;

    void Start()
    {
        DOTween.Init();
        if (autoRecord) StartCoroutine(RecordAll());
        else
        {
            if (hintLabel != null) hintLabel.text = "1/2/3 = mode   ·   Q/W/E = momen   ·   Space = putar";
            Play(_moment, _mode);
        }
    }

    void Update()
    {
        if (autoRecord) return;
        bool changed = false;
        if (Input.GetKeyDown(KeyCode.Alpha1)) { _mode = Mode.Polos; changed = true; }
        if (Input.GetKeyDown(KeyCode.Alpha2)) { _mode = Mode.DOTween; changed = true; }
        if (Input.GetKeyDown(KeyCode.Alpha3)) { _mode = Mode.DOTweenFeel; changed = true; }
        if (Input.GetKeyDown(KeyCode.Q)) { _moment = Moment.Nyawa; changed = true; }
        if (Input.GetKeyDown(KeyCode.W)) { _moment = Moment.Menang; changed = true; }
        if (Input.GetKeyDown(KeyCode.E)) { _moment = Moment.Hukuman; changed = true; }
        if (Input.GetKeyDown(KeyCode.Space)) changed = true;
        if (changed) Play(_moment, _mode);
    }

    // ------------------------------------------------------------------
    // Rekam semua momen x mode ke PNG
    // ------------------------------------------------------------------

    IEnumerator RecordAll()
    {
        if (hintLabel != null) hintLabel.text = "";
        string root = Path.GetFullPath(Path.Combine(Application.dataPath, "..", outputFolder));
        Directory.CreateDirectory(root);
        Time.captureFramerate = frameRate;
        int frames = Mathf.RoundToInt(momentDuration * frameRate);

        for (int m = 0; m < 3; m++)
        {
            for (int d = 0; d < 3; d++)
            {
                string dir = Path.Combine(root, $"{m + 1}_{(Moment)m}_{d + 1}_{(Mode)d}");
                if (Directory.Exists(dir)) Directory.Delete(dir, true);
                Directory.CreateDirectory(dir);

                Play((Moment)m, (Mode)d);
                for (int f = 0; f < frames; f++)
                {
                    ScreenCapture.CaptureScreenshot(Path.Combine(dir, $"f_{f:0000}.png"));
                    yield return null;
                }
            }
        }

        Time.captureFramerate = 0;
        StopCurrent();
        if (momentLabel != null) momentLabel.text = "Rekaman selesai!";
        if (modeLabel != null) modeLabel.text = "SELESAI";
        Debug.Log("[Knowledge Sharing] Rekaman selesai: " + root);
    }

    // ------------------------------------------------------------------
    // Putar satu momen
    // ------------------------------------------------------------------

    public void Play(Moment moment, Mode mode)
    {
        StopCurrent();
        _moment = moment;
        _mode = mode;

        modeLabel.text = ModeTexts[(int)mode];
        modeBadge.color = ModeColors[(int)mode];
        momentLabel.text = MomentTexts[(int)moment];

        heartsGroup.SetActive(moment == Moment.Nyawa);
        winGroup.SetActive(moment == Moment.Menang);
        punishGroup.SetActive(moment == Moment.Hukuman);

        switch (moment)
        {
            case Moment.Nyawa: _playing = StartCoroutine(PlayNyawa(mode)); break;
            case Moment.Menang: _playing = StartCoroutine(PlayMenang(mode)); break;
            case Moment.Hukuman: _playing = StartCoroutine(PlayHukuman(mode)); break;
        }
    }

    void StopCurrent()
    {
        if (_playing != null) StopCoroutine(_playing);
        _playing = null;
        DOTween.KillAll();
        foreach (MMF_Player p in new[] { lifeLostFeedback, winFeedback, punishFeedback })
        {
            if (p == null) continue;
            p.StopFeedbacks();
            p.RestoreInitialValues();
        }
        Time.timeScale = 1f;
    }

    // Momen 1 --------------------------------------------------------

    IEnumerator PlayNyawa(Mode mode)
    {
        for (int i = 0; i < hearts.Length; i++)
        {
            hearts[i].gameObject.SetActive(true);
            hearts[i].localScale = Vector3.one;
            Color c = heartImages[i].color; c.a = 1f; heartImages[i].color = c;
        }
        heartsGroup.transform.localScale = Vector3.one;

        yield return new WaitForSeconds(0.6f);
        LoseHeart(2, mode);
        yield return new WaitForSeconds(1.2f);
        LoseHeart(1, mode);
    }

    void LoseHeart(int i, Mode mode)
    {
        if (mode == Mode.Polos)
        {
            hearts[i].gameObject.SetActive(false);
            return;
        }

        // DOTween: hati membesar sebentar lalu mengecil dan memudar.
        DOTween.Sequence()
            .Append(hearts[i].DOScale(1.5f, 0.12f).SetEase(Ease.OutQuad))
            .Append(hearts[i].DOScale(0f, 0.3f).SetEase(Ease.InBack))
            .Join(heartImages[i].DOFade(0f, 0.3f))
            .SetLink(hearts[i].gameObject);

        // Feel: shake, flash merah, freeze frame, suara.
        if (mode == Mode.DOTweenFeel) lifeLostFeedback.PlayFeedbacks();
    }

    // Momen 2 --------------------------------------------------------

    IEnumerator PlayMenang(Mode mode)
    {
        winPanel.gameObject.SetActive(false);
        winPanel.anchoredPosition = Vector2.zero;
        winPanel.localScale = Vector3.one;
        trophy.localScale = Vector3.one;

        yield return new WaitForSeconds(0.6f);
        winPanel.gameObject.SetActive(true);
        if (mode == Mode.Polos) yield break;

        // DOTween: panel meluncur dari atas, piala muncul dengan pantulan.
        winPanel.anchoredPosition = new Vector2(0f, 1100f);
        trophy.localScale = Vector3.zero;
        Sequence s = DOTween.Sequence()
            .Append(winPanel.DOAnchorPosY(0f, 0.55f).SetEase(Ease.OutBack, 1.2f));
        // Feel: dipicu tepat saat panel mendarat.
        if (mode == Mode.DOTweenFeel) s.AppendCallback(() => winFeedback.PlayFeedbacks());
        s.Append(trophy.DOScale(1f, 0.4f).SetEase(Ease.OutBack, 2.5f))
         .SetLink(winPanel.gameObject);
    }

    // Momen 3 --------------------------------------------------------

    IEnumerator PlayHukuman(Mode mode)
    {
        banner.gameObject.SetActive(false);
        banner.localScale = Vector3.one;
        bannerGroup.alpha = 1f;
        barFill.fillAmount = 1f;
        barFill.color = barNormalColor;

        yield return new WaitForSeconds(0.6f);
        banner.gameObject.SetActive(true);

        if (mode == Mode.Polos)
        {
            barFill.color = barLockColor;
            yield return new WaitForSeconds(2.2f);
            banner.gameObject.SetActive(false);
            barFill.fillAmount = 0f;
            yield break;
        }

        // DOTween: banner pop-in, bar hitung mundur berubah warna, banner memudar.
        banner.localScale = Vector3.one * 0.3f;
        bannerGroup.alpha = 0f;
        DOTween.Sequence()
            .Append(banner.DOScale(1f, 0.35f).SetEase(Ease.OutBack, 2f))
            .Join(bannerGroup.DOFade(1f, 0.15f))
            .Join(barFill.DOColor(barLockColor, 0.2f))
            .AppendInterval(1.6f)
            .Append(bannerGroup.DOFade(0f, 0.3f))
            .SetLink(banner.gameObject);
        barFill.DOFillAmount(0f, 2.3f).SetEase(Ease.Linear).SetLink(barFill.gameObject);

        // Feel: getar meja, flash biru, freeze frame, suara kunci.
        if (mode == Mode.DOTweenFeel) punishFeedback.PlayFeedbacks();
    }
}
