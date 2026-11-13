using System.Collections;
using System.IO;
using DG.Tweening;
using MoreMountains.Feedbacks;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// "Juice Ladder": satu aksi yang sama (bola Miauw meluncur ke finish) diputar 6 kali.
// Setiap tahap menambah satu lapis juice. Dipasang oleh Tools > Knowledge Sharing > Build Juice Ladder (3D).
//
// Auto Record = true : tekan Play, semua tahap direkam jadi PNG ke <proyek>/KnowledgeSharingCaptures/JuiceLadder.
// Auto Record = false: kontrol manual untuk OBS. 1..6 = pilih tahap, Space = putar ulang, Enter = putar semua.
public class KSJuiceLadderDirector : MonoBehaviour
{
    [Header("Rekam otomatis")]
    public bool autoRecord = true;
    public int frameRate = 30;
    public float stageDuration = 3.8f;
    public string outputFolder = "KnowledgeSharingCaptures/JuiceLadder";

    [Header("Objek 3D")]
    public Transform ball;          // cangkang bola (berputar)
    public Transform miauw;         // kucing di dalam bola (tidak berputar)
    public GameObject eyesNormal;
    public GameObject eyesHappy;
    public Transform fish;
    public Transform bowl;
    public Vector3 startPos;
    public Vector3 endPos;
    public float ballScale = 1.25f;
    public float ballRadius = 0.625f;
    public float miauwScale = 1.25f;

    [Header("UI")]
    public TMP_Text stageLabel;
    public Image stageBadge;
    public TMP_Text[] chipLabels;
    public Image[] chips;
    public RectTransform scorePanel;
    public TMP_Text scoreText;
    public RectTransform finishBanner;
    public CanvasGroup finishBannerGroup;

    [Header("Feel")]
    public MMF_Player shakeFreezeFeedback;   // tahap 5
    public MMF_Player fullImpactFeedback;    // tahap 6

    static readonly string[] StageNames =
    {
        "Polos",
        "Easing",
        "Squash & Stretch",
        "UI Juice",
        "Shake & Freeze",
        "Flash, Confetti & SFX",
    };

    static readonly Color Grey = new Color(0.79f, 0.75f, 0.85f);
    static readonly Color DOTweenOrange = new Color(1f, 0.54f, 0.12f);
    static readonly Color FeelCyan = new Color(0.18f, 0.77f, 0.91f);
    static readonly Color ChipOff = new Color(1f, 0.957f, 0.89f, 0.55f);
    static readonly Color Ink = new Color(0.169f, 0.118f, 0.247f);

    int _stage = 1;
    Coroutine _playing;
    Vector3 _bowlScale;
    Vector3 _fishPos;

    void Awake()
    {
        if (bowl != null) _bowlScale = bowl.localScale;
        if (fish != null) _fishPos = fish.localPosition;
    }

    void Start()
    {
        DOTween.Init();
        if (autoRecord) StartCoroutine(RecordAll());
        else Play(_stage);
    }

    void Update()
    {
        if (autoRecord) return;
        for (int i = 1; i <= 6; i++)
            if (Input.GetKeyDown(KeyCode.Alpha0 + i)) Play(i);
        if (Input.GetKeyDown(KeyCode.Space)) Play(_stage);
        if (Input.GetKeyDown(KeyCode.Return)) StartCoroutine(PlayAllLoop());
    }

    void LateUpdate()
    {
        // Miauw ikut posisi bola, tanpa ikut berputar, tapi ikut squash & stretch.
        if (miauw != null && ball != null)
        {
            miauw.position = ball.position;
            miauw.localScale = ball.localScale / ballScale * miauwScale;
        }
    }

    IEnumerator PlayAllLoop()
    {
        for (int i = 1; i <= 6; i++)
        {
            Play(i);
            yield return new WaitForSeconds(stageDuration);
        }
    }

    IEnumerator RecordAll()
    {
        string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", outputFolder));
        if (Directory.Exists(dir)) Directory.Delete(dir, true);
        Directory.CreateDirectory(dir);
        Time.captureFramerate = frameRate;
        int perStage = Mathf.RoundToInt(stageDuration * frameRate);
        int frame = 0;

        for (int s = 1; s <= 6; s++)
        {
            Play(s);
            for (int f = 0; f < perStage; f++)
            {
                ScreenCapture.CaptureScreenshot(Path.Combine(dir, $"f_{frame++:0000}.png"));
                yield return null;
            }
        }

        Time.captureFramerate = 0;
        stageLabel.text = "REKAMAN SELESAI";
        Debug.Log("[Knowledge Sharing] Juice Ladder selesai direkam: " + dir);
    }

    // ------------------------------------------------------------------

    public void Play(int stage)
    {
        StopAll();
        _stage = stage;
        SetupLabels(stage);
        ResetScene();
        _playing = StartCoroutine(RunStage(stage));
    }

    void StopAll()
    {
        if (_playing != null) StopCoroutine(_playing);
        _playing = null;
        DOTween.KillAll();
        foreach (MMF_Player p in new[] { shakeFreezeFeedback, fullImpactFeedback })
        {
            if (p == null) continue;
            p.StopFeedbacks();
            p.RestoreInitialValues();
        }
        Time.timeScale = 1f;
    }

    void SetupLabels(int stage)
    {
        stageLabel.text = StageNames[stage - 1];
        stageBadge.color = stage == 1 ? Grey : stage <= 4 ? DOTweenOrange : FeelCyan;
        for (int i = 0; i < chips.Length; i++)
        {
            bool on = i < stage;
            Color c = i == 0 ? Grey : i <= 3 ? DOTweenOrange : FeelCyan;
            chips[i].color = on ? c : ChipOff;
            chipLabels[i].color = on ? Ink : new Color(Ink.r, Ink.g, Ink.b, 0.45f);
            chips[i].transform.localScale = Vector3.one;
            chipLabels[i].text = (i == 0 ? "" : "+ ") + StageNames[i];
        }
        // Chip tahap baru sedikit membal (meta-UI, bukan bagian demo).
        chips[stage - 1].transform.DOPunchScale(Vector3.one * 0.15f, 0.35f, 6).SetUpdate(true);
    }

    void ResetScene()
    {
        ball.position = startPos;
        ball.rotation = Quaternion.identity;
        ball.localScale = Vector3.one * ballScale;
        if (bowl != null) bowl.localScale = _bowlScale;
        if (fish != null) fish.localPosition = _fishPos;
        SetEyes(false);

        scoreText.text = "0";
        scorePanel.localScale = Vector3.one;
        finishBanner.gameObject.SetActive(false);
        finishBanner.localScale = Vector3.one;
        finishBannerGroup.alpha = 1f;
    }

    void SetEyes(bool happy)
    {
        if (eyesNormal != null) eyesNormal.SetActive(!happy);
        if (eyesHappy != null) eyesHappy.SetActive(happy);
    }

    IEnumerator RunStage(int stage)
    {
        yield return new WaitForSeconds(0.5f);

        float distance = Vector3.Distance(startPos, endPos);
        Vector3 rollAxis = Vector3.Cross(Vector3.up, (endPos - startPos).normalized);
        float rollDegrees = distance / ballRadius * Mathf.Rad2Deg;
        const float moveTime = 1.1f;

        // ---------------- Tahap 1: polos (tanpa library apa pun) ----------------
        if (stage == 1)
        {
            float t = 0f;
            while (t < moveTime)
            {
                t += Time.deltaTime;
                ball.position = Vector3.Lerp(startPos, endPos, t / moveTime);
                yield return null;
            }
            ball.position = endPos;
            scoreText.text = "100";
            finishBanner.gameObject.SetActive(true);
            yield break;
        }

        // ---------------- Tahap 2+: DOTween ----------------
        Sequence s = DOTween.Sequence().SetLink(ball.gameObject);

        if (stage >= 3)
        {
            // Antisipasi: bola "jongkok" sebelum meluncur.
            s.Append(ball.DOScale(new Vector3(1.2f, 0.8f, 1.2f) * ballScale, 0.15f).SetEase(Ease.OutQuad));
            s.Append(ball.DOScale(new Vector3(0.85f, 1.1f, 0.85f) * ballScale, 0.1f));
            s.Append(ball.DOScale(Vector3.one * ballScale, 0.2f));
        }

        float moveStart = stage >= 3 ? 0.25f : 0f;
        // Satu tween menggerakkan posisi sekaligus memutar bola (menggelinding) dengan ease yang sama.
        s.Insert(moveStart, DOVirtual.Float(0f, 1f, moveTime, p =>
        {
            ball.position = Vector3.LerpUnclamped(startPos, endPos, p);
            ball.rotation = Quaternion.AngleAxis(p * rollDegrees, rollAxis);
        }).SetEase(Ease.InOutCubic));
        s.InsertCallback(moveStart + moveTime, () => OnArrive(stage));
    }

    void OnArrive(int stage)
    {
        if (stage < 4)
        {
            scoreText.text = "100";
            finishBanner.gameObject.SetActive(true);
        }

        if (stage >= 3)
        {
            // Squash saat mendarat, mangkuk membal, ikan melompat, Miauw senang.
            ball.DOPunchScale(new Vector3(0.35f, -0.3f, 0.35f) * ballScale, 0.45f, 6, 0.6f);
            if (bowl != null) bowl.DOPunchScale(_bowlScale * 0.15f, 0.4f, 6);
            if (fish != null) fish.DOLocalJump(_fishPos, 0.9f, 1, 0.6f);
            SetEyes(true);
        }

        if (stage >= 4)
        {
            // UI juice: banner pop-in, skor count-up, panel skor punch.
            finishBanner.gameObject.SetActive(true);
            finishBanner.localScale = Vector3.one * 0.2f;
            finishBannerGroup.alpha = 0f;
            finishBanner.DOScale(1f, 0.4f).SetEase(Ease.OutBack, 2.2f);
            finishBannerGroup.DOFade(1f, 0.15f);
            DOVirtual.Float(0f, 100f, 0.7f, v => scoreText.text = Mathf.RoundToInt(v).ToString()).SetEase(Ease.OutCubic);
            scorePanel.DOPunchScale(Vector3.one * 0.25f, 0.5f, 7);
        }

        if (stage == 5) shakeFreezeFeedback.PlayFeedbacks();
        if (stage == 6) fullImpactFeedback.PlayFeedbacks();
    }
}
