using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

public enum MenuScreen { Home, CatSelect, LevelSelect, TutorialSelect }

// Mengatur layar di scene MainMenu: Home -> Cat Select -> Level Select -> match.
public class MainMenuFlow : MonoBehaviour
{
    [SerializeField] MenuScreenBase home;
    [SerializeField] MenuScreenBase catSelect;
    [SerializeField] MenuScreenBase levelSelect;
    [SerializeField] MenuScreenBase tutorialSelect;

    [Header("Transisi")]
    [Tooltip("Strip penyapu (dibuat lewat menu Tools > Maze Rivals > Tambah Transisi Antar Menu). Boleh kosong.")]
    [SerializeField] RectTransform sweep;
    [SerializeField] float sweepTime = 0.6f;
    [SerializeField] float outTime = 0.22f;
    [SerializeField] float inTime = 0.38f;
    [SerializeField] float slideDistance = 260f;

    MenuScreenBase _current;
    bool _transitioning;

    // Dipakai MenuScreenBase untuk mengunci input selama transisi berlangsung.
    public bool IsTransitioning => _transitioning;

    void Start()
    {
        // Navigasi keyboard bawaan EventSystem dimatikan; navigasi menu ditangani IMenuInput (keyboard + Arduino).
        if (EventSystem.current != null) EventSystem.current.sendNavigationEvents = false;

        Sfx.Music(MusicId.Menu);

        MenuScreen start = GameSceneLoader.PendingMenuScreen;
        GameSceneLoader.PendingMenuScreen = MenuScreen.Home;
        Show(start);
    }

    public void Show(MenuScreen screen)
    {
        if (_transitioning) return; // abaikan permintaan saat transisi berjalan (anti race condition)
        MenuScreenBase next = Get(screen);
        if (next == null) return;
        if (next == _current) { SwitchTo(next); return; }

        if (_current == null || !isActiveAndEnabled) { SwitchTo(next); return; }
        StartCoroutine(Transition(_current, next, Rank(screen) >= Rank(CurrentScreen())));
    }

    MenuScreen CurrentScreen()
    {
        if (_current == catSelect) return MenuScreen.CatSelect;
        if (_current == levelSelect) return MenuScreen.LevelSelect;
        if (_current == tutorialSelect) return MenuScreen.TutorialSelect;
        return MenuScreen.Home;
    }

    static int Rank(MenuScreen s)
    {
        switch (s)
        {
            case MenuScreen.TutorialSelect: return 1;
            case MenuScreen.CatSelect: return 1;
            case MenuScreen.LevelSelect: return 2;
            default: return 0;
        }
    }

    void SwitchTo(MenuScreenBase next)
    {
        foreach (var s in new[] { home, catSelect, levelSelect, tutorialSelect })
            if (s != null) s.gameObject.SetActive(s == next);

        _current = next;
        _current.Enter(this);
    }

    IEnumerator Transition(MenuScreenBase from, MenuScreenBase to, bool forward)
    {
        _transitioning = true;
        float dir = forward ? 1f : -1f;
        Sfx.Play(forward ? SfxId.UiPauseOpen : SfxId.UiPauseClose);

        var fromRt = (RectTransform)from.transform;
        var toRt = (RectTransform)to.transform;
        var fromGroup = Group(from.gameObject);
        var toGroup = Group(to.gameObject);
        Vector2 fromPos = fromRt.anchoredPosition, toPos = toRt.anchoredPosition;
        fromGroup.interactable = false;

        float width = ((RectTransform)transform).rect.width;
        float sweepFrom = dir * (width * 0.5f + 700f);
        float swapAt = Mathf.Max(outTime, sweepTime * 0.5f);
        bool swapped = false;
        List<Transform> pop = null;
        List<Vector3> popScale = null;
        float inStart = 0f;

        if (sweep != null) { sweep.gameObject.SetActive(true); SetSweep(sweepFrom); }

        float t0 = Time.unscaledTime;
        while (true)
        {
            float t = Time.unscaledTime - t0;

            if (sweep != null)
                SetSweep(Mathf.Lerp(sweepFrom, -sweepFrom, EaseInOut(Mathf.Clamp01(t / sweepTime))));

            if (!swapped)
            {
                float p = EaseIn(Mathf.Clamp01(t / outTime));
                fromGroup.alpha = 1f - p;
                fromRt.anchoredPosition = fromPos + new Vector2(-dir * slideDistance * p, 0f);
                if (t >= swapAt)
                {
                    swapped = true;
                    from.gameObject.SetActive(false);
                    fromGroup.alpha = 1f;
                    fromRt.anchoredPosition = fromPos;
                    fromGroup.interactable = true;

                    toGroup.alpha = 0f;
                    to.gameObject.SetActive(true);
                    _current = to;
                    to.Enter(this);
                    CollectPop(toRt, to, out pop, out popScale);
                    inStart = Time.unscaledTime;
                }
            }
            else
            {
                float ti = Time.unscaledTime - inStart;
                float p = EaseOut(Mathf.Clamp01(ti / inTime));
                toGroup.alpha = p;
                toRt.anchoredPosition = toPos + new Vector2(dir * slideDistance * (1f - p), 0f);
                if (pop != null)
                    for (int i = 0; i < pop.Count; i++)
                    {
                        float k = Mathf.Clamp01((ti - 0.05f * i) / 0.4f);
                        pop[i].localScale = popScale[i] * Mathf.Max(0f, 0.8f + 0.2f * EaseOutBack(k));
                    }
                if (ti >= inTime + 0.05f * (pop != null ? pop.Count : 0) + 0.1f && t >= sweepTime) break;
            }
            yield return null;
        }

        toGroup.alpha = 1f;
        toRt.anchoredPosition = toPos;
        if (pop != null)
            for (int i = 0; i < pop.Count; i++) if (pop[i] != null) pop[i].localScale = popScale[i];
        if (sweep != null) sweep.gameObject.SetActive(false);
        _transitioning = false;
    }

    void SetSweep(float x) => sweep.anchoredPosition = new Vector2(x, 0f);

    // Anak langsung layar (selain latar penuh) yang muncul bergantian. Layar Home sudah punya MenuIntro sendiri.
    static void CollectPop(RectTransform root, MenuScreenBase screen, out List<Transform> items, out List<Vector3> scales)
    {
        items = new List<Transform>();
        scales = new List<Vector3>();
        if (screen.GetComponent<MenuIntro>() != null) return;
        foreach (RectTransform c in root)
        {
            if (!c.gameObject.activeSelf) continue;
            if (c.anchorMin == Vector2.zero && c.anchorMax == Vector2.one) continue;
            if (items.Count >= 10) break;
            items.Add(c);
            scales.Add(c.localScale);
            c.localScale = scales[scales.Count - 1] * 0.8f;
        }
    }

    static CanvasGroup Group(GameObject go)
    {
        var g = go.GetComponent<CanvasGroup>();
        return g != null ? g : go.AddComponent<CanvasGroup>();
    }

    static float EaseIn(float x) => x * x;
    static float EaseOut(float x) => 1f - (1f - x) * (1f - x) * (1f - x);
    static float EaseInOut(float x) => x < 0.5f ? 4f * x * x * x : 1f - Mathf.Pow(-2f * x + 2f, 3f) * 0.5f;
    static float EaseOutBack(float x)
    {
        const float c1 = 1.70158f, c3 = c1 + 1f;
        float u = x - 1f;
        return 1f + c3 * u * u * u + c1 * u * u;
    }

    MenuScreenBase Get(MenuScreen screen)
    {
        switch (screen)
        {
            case MenuScreen.CatSelect: return catSelect;
            case MenuScreen.LevelSelect: return levelSelect;
            case MenuScreen.TutorialSelect: return tutorialSelect;
            default: return home;
        }
    }
}

public abstract class MenuScreenBase : MonoBehaviour
{
    protected MainMenuFlow Flow { get; private set; }
    protected GameSceneLoader Loader => GameSceneLoader.Instance;

    int _enterFrame = -1;

    // Null di frame layar dibuka, supaya tombol yang membuka layar ini tidak ikut terbaca di layar baru.
    protected InputProvider Inputs => Time.frameCount == _enterFrame || (Flow != null && Flow.IsTransitioning) ? null : InputProvider.Instance;

    public void Enter(MainMenuFlow flow)
    {
        Flow = flow;
        _enterFrame = Time.frameCount;
        OnEnter();
    }

    protected abstract void OnEnter();
}
