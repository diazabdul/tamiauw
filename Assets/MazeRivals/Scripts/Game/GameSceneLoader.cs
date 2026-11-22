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
            LoadLevel(pending);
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
                LoadLevel(level);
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

    public void LoadLevel(LevelData level)
    {
        if (_isLoading || level == null) return;
        _currentLevel = level;
        Match.EnsureDefaults(catRoster);
        StartCoroutine(LoadLevelRoutine(level));
    }

    public void LoadLevel(int index)
    {
        if (levelRegistry == null) return;
        LevelData level = levelRegistry.GetLevel(index);
        if (level != null) LoadLevel(level);
    }

    IEnumerator LoadMainMenuRoutine()
    {
        _isLoading = true;
        ShowLoading("Memuat Menu...");

        if (!string.IsNullOrEmpty(_currentLevelScene))
        {
            yield return SceneManager.UnloadSceneAsync(_currentLevelScene);
            _currentLevelScene = null;
            _currentLevel = null;
        }

        string menuName = sceneConfig != null ? sceneConfig.mainMenuScene.Name : "MainMenu";
        yield return LoadSceneRoutine(menuName, true);
        _isLoading = false;
    }

    IEnumerator LoadLevelRoutine(LevelData level)
    {
        _isLoading = true;
        ShowLoading("Memuat " + level.levelName + "...");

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
        yield return LoadSceneRoutine(sceneName, true);
        _currentLevelScene = sceneName;

        Scene levelScene = SceneManager.GetSceneByName(sceneName);
        if (levelScene.IsValid())
            SceneManager.SetActiveScene(levelScene);

        _isLoading = false;
        HideLoading();

        RoundManager rm = FindObjectOfType<RoundManager>();
        if (rm != null) rm.OnLevelLoaded(level);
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
