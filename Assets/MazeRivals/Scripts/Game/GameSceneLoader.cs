using UnityEngine;
using UnityEngine.SceneManagement;
using Eflatun.SceneReference;
using System.Collections;

public class GameSceneLoader : MonoBehaviour
{
    public static GameSceneLoader Instance { get; private set; }
    public static string PendingScene;

    // Tutorial: level yang dimuat setelah tutorial selesai (null = kembali ke menu), dan layar tujuan di menu.
    public static LevelData AfterTutorial;
    public static int TutorialPart = 1;   // 1 = dasar, 2 = jebakan (kompor, minyak, lem)
    public static MenuScreen TutorialReturnScreen = MenuScreen.Home;

    // Level uji sementara (belum terdaftar di LevelRegistry), diisi oleh Play Current Scene di editor.
    public static LevelData PendingLevel;

    [SerializeField] SceneConfig sceneConfig;
    [SerializeField] LevelRegistry levelRegistry;
    [SerializeField] CatRoster catRoster;
    [SerializeField] GameConfig config;
    [SerializeField] GameObject loadingPanel;
    [SerializeField] UnityEngine.UI.Image loadingBar;
    [SerializeField] UnityEngine.UI.Text loadingText;

    LoadingScreenUI _screen;
    string _currentLevelScene;
    LevelData _currentLevel;
    bool _isLoading;

    public LevelData CurrentLevel => _currentLevel;
    public LevelRegistry Registry => levelRegistry;
    public GameConfig Config => config;
    public SceneConfig SceneConfig => sceneConfig;
    public CatRoster Cats => catRoster;
    public MatchSetup Match { get; } = new MatchSetup();
    public bool IsLoading => _isLoading;

    void Awake()
    {
        if (Instance != null)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    void Start()
    {
        if (loadingPanel != null)
            loadingPanel.SetActive(false);

        if (PendingLevel != null)
        {
            LevelData pending = PendingLevel;
            PendingLevel = null;
            PendingScene = null;
            LoadLevel(pending, true);   // dari editor (Play Current Scene): loading singkat
            return;
        }

        string target = PendingScene;
        PendingScene = null;
        string menuName = sceneConfig != null ? sceneConfig.mainMenuScene.Name : "MainMenu";

        if (!string.IsNullOrEmpty(target) && target != menuName)
        {
            LevelData level = levelRegistry != null ? levelRegistry.FindBySceneName(target) : null;
            if (level != null)
            {
                LoadLevel(level, true);
                return;
            }
            Debug.LogError("Scene '" + target + "' belum terdaftar di LevelRegistry. " +
                "Buat LevelData untuk scene ini dan tambahkan ke LevelRegistry. Kembali ke MainMenu.");
        }

        StartCoroutine(LoadSceneRoutine(menuName, false));
    }

    // Layar yang dibuka saat MainMenu dimuat (dibaca MainMenuFlow).
    public static MenuScreen PendingMenuScreen = MenuScreen.Home;

    public void LoadMainMenu(MenuScreen screen = MenuScreen.Home)
    {
        if (_isLoading) return;
        PendingMenuScreen = screen;
        StartCoroutine(LoadMainMenuRoutine());
    }

    // quick = loading singkat (muat langsung dari editor); selain itu lama loading diacak oleh LoadingScreenUI.
    public void LoadLevel(LevelData level, bool quick = false)
    {
        if (_isLoading || level == null) return;
        _currentLevel = level;
        Match.EnsureDefaults(catRoster);
        StartCoroutine(LoadLevelRoutine(level, quick));
    }

    public void LoadLevel(int index)
    {
        if (levelRegistry == null) return;
        LevelData level = levelRegistry.GetLevel(index);
        if (level != null) LoadLevel(level);
    }

    LoadingScreenUI GetScreen()
    {
        if (_screen == null) _screen = LoadingScreenUI.Create(transform);
        return _screen;
    }

    IEnumerator LoadMainMenuRoutine()
    {
        _isLoading = true;
        LoadingScreenUI screen = GetScreen();
        if (screen != null) yield return screen.Show("Back to Menu", "", null, null, screen.PickDuration(true), false);
        else ShowLoading("Loading Menu...");

        if (!string.IsNullOrEmpty(_currentLevelScene))
        {
            yield return SceneManager.UnloadSceneAsync(_currentLevelScene);
            _currentLevelScene = null;
            _currentLevel = null;
        }

        string menuName = sceneConfig != null ? sceneConfig.mainMenuScene.Name : "MainMenu";
        if (screen != null) yield return LoadWithScreen(screen, menuName, screen.PickDuration(true));
        else yield return LoadSceneRoutine(menuName, true);

        _isLoading = false;
        if (screen != null) yield return screen.Hide();
    }

    IEnumerator LoadLevelRoutine(LevelData level, bool quick)
    {
        _isLoading = true;
        LoadingScreenUI screen = GetScreen();
        float duration = 0f;
        if (screen != null)
        {
            string d = LevelDisplay.Difficulty(level);
            string info = level.isTutorial ? "" : (d.Length > 0 ? d + "  |  " : "") + LevelDisplay.SkillLabel(level);
            duration = screen.PickDuration(quick);
            yield return screen.Show(level.levelName, info, Match.A.cat, Match.B.cat, duration, true);
        }
        else ShowLoading("Loading " + level.levelName + "...");

        string bootstrapperName = sceneConfig != null ? sceneConfig.bootstrapperScene.Name : "Bootstrapper";

        for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
        {
            Scene s = SceneManager.GetSceneAt(i);
            if (s.name != bootstrapperName)
            {
                yield return SceneManager.UnloadSceneAsync(s);
            }
        }

        string sceneName = level.SceneName;
        if (screen != null) yield return LoadWithScreen(screen, sceneName, duration);
        else yield return LoadSceneRoutine(sceneName, true);
        _currentLevelScene = sceneName;

        Scene levelScene = SceneManager.GetSceneByName(sceneName);
        if (levelScene.IsValid())
            SceneManager.SetActiveScene(levelScene);

        _isLoading = false;
        if (screen != null) StartCoroutine(screen.Hide());
        else HideLoading();

        RoundManager rm = FindObjectOfType<RoundManager>();
        if (rm != null) rm.OnLevelLoaded(level);
    }

    // Memuat scene di latar, tetapi scene baru baru diaktifkan setelah waktu loading habis dan bar penuh,
    // supaya isi level (bola, fisika) tidak berjalan di balik layar loading.
    IEnumerator LoadWithScreen(LoadingScreenUI screen, string sceneName, float duration)
    {
        AsyncOperation op = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Additive);
        if (op == null)
        {
            Debug.LogError("Scene not found: " + sceneName);
            _isLoading = false;
            yield return screen.Hide();
            yield break;
        }

        op.allowSceneActivation = false;
        float start = Time.unscaledTime;
        while (true)
        {
            bool ready = op.progress >= 0.9f;
            if (screen.Tick(Time.unscaledTime - start, ready)) break;
            yield return null;
        }
        yield return screen.Complete();
        op.allowSceneActivation = true;
        yield return op;
    }

    IEnumerator LoadSceneRoutine(string sceneName, bool showProgress)
    {
        AsyncOperation op = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Additive);
        if (op == null)
        {
            Debug.LogError("Scene tidak ditemukan: " + sceneName);
            HideLoading();
            _isLoading = false;
            yield break;
        }

        while (!op.isDone)
        {
            if (showProgress && loadingBar != null)
                loadingBar.fillAmount = Mathf.Clamp01(op.progress / 0.9f);
            yield return null;
        }

        if (showProgress)
            HideLoading();
    }

    void ShowLoading(string text)
    {
        if (loadingPanel != null) loadingPanel.SetActive(true);
        if (loadingBar != null) loadingBar.fillAmount = 0f;
        if (loadingText != null) loadingText.text = text;
    }

    void HideLoading()
    {
        if (loadingPanel != null) loadingPanel.SetActive(false);
    }
}
