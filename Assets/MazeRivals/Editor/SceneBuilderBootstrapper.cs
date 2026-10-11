using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using Eflatun.SceneReference;
using TMPro;
using System.IO;
using System.Collections.Generic;

public class SceneBuilderBootstrapper
{
    const string MatDir = "Assets/MazeRivals/Materials";
    const string ConfigDir = "Assets/MazeRivals/Config";
    const string PhysMatDir = "Assets/MazeRivals/PhysicMaterials";

    [MenuItem("Tools/Maze Rivals/Build All Scenes", priority = 0)]
    static void BuildAll()
    {
        BuildBootstrapperScene();
        BuildMainMenuScene();
        SceneBuilderLevel.BuildMejaDapur();
        SyncBuildSettings();
        Debug.Log("=== Semua scene berhasil dibangun ===");
    }

    [MenuItem("Tools/Maze Rivals/Rebuild Bootstrapper", priority = 1)]
    static void RebuildBootstrapper()
    {
        BuildBootstrapperScene();
        SyncBuildSettings();
        Debug.Log("Bootstrapper rebuilt.");
    }

    static void BuildBootstrapperScene()
    {
        if (!EnsureGameUIPrefabReady()) return;
        BuildBootstrapperSceneInternal();
    }

    static void BuildBootstrapperSceneInternal()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        EnsureDir(MatDir);
        EnsureDir(ConfigDir);
        EnsureDir(PhysMatDir);

        // --- GameConfig ---
        GameConfig config = GetOrCreateConfig();
        EnsurePunishmentSettings(config);

        // --- Physic Materials ---
        PhysicMaterial pmBola = GetOrCreatePhysMat(PhysMatDir + "/PM_Bola.physicMaterial",
            0.4f, 0.4f, 0f, PhysicMaterialCombine.Average, PhysicMaterialCombine.Minimum);

        // --- Ball Materials ---
        Material ballMatA = GetOrCreateMaterial(MatDir + "/BallMatPlayerA.mat", new Color(1f, 0.5f, 0.1f));
        Material ballMatB = GetOrCreateMaterial(MatDir + "/BallMatPlayerB.mat", new Color(0.2f, 0.5f, 1f));

        // --- Level Data & Registry ---
        LevelData mejaDapurLevel = GetOrCreateLevelData(ConfigDir + "/Level_MejaDapur.asset",
            "Meja Dapur", "Assets/Scenes/Level_MejaDapur.unity", new Vector3(10.62f, 6.5f, 0));

        LevelRegistry registry = GetOrCreateRegistry(ConfigDir + "/LevelRegistry.asset",
            new LevelData[] { mejaDapurLevel });

        // --- SceneConfig ---
        SceneConfig sceneConfig = GetOrCreateSceneConfig(ConfigDir + "/SceneConfig.asset");

        // ==========================================================
        // ROOT: Persistent (DontDestroyOnLoad)
        // ==========================================================

        GameObject persistRoot = new GameObject("--- PERSISTENT ---");
        var marker = persistRoot.AddComponent<PersistentMarker>();

        // --- Bola ---
        EnsureTagExists("Ball");
        Vector3 ballDefaultPos = new Vector3(10.62f, 6.5f, 0);

        GameObject bola = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        bola.name = "Bola_Miauw";
        bola.transform.SetParent(persistRoot.transform);
        bola.transform.position = ballDefaultPos;
        bola.tag = "Ball";
        bola.SetActive(false);

        SphereCollider ballSC = bola.GetComponent<SphereCollider>();
        ballSC.sharedMaterial = pmBola;

        bola.GetComponent<Renderer>().sharedMaterial = ballMatA;

        Rigidbody ballRb = bola.AddComponent<Rigidbody>();
        ballRb.mass = 1f;
        ballRb.drag = 0.3f;
        ballRb.angularDrag = 0.5f;
        ballRb.interpolation = RigidbodyInterpolation.Interpolate;
        ballRb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

        var ballCtrl = bola.AddComponent<BallController>();
        SetField(ballCtrl, "config", config);

        // --- Miauw (karakter mengikuti bola) ---
        GameObject miauwPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Mesh/Miauw.fbx");
        if (miauwPrefab != null)
        {
            GameObject miauw = (GameObject)PrefabUtility.InstantiatePrefab(miauwPrefab);
            miauw.name = "Miauw";
            miauw.transform.SetParent(persistRoot.transform);
            miauw.transform.position = ballDefaultPos;
            miauw.transform.rotation = Quaternion.Euler(0, -90, 0);
            RemoveAllColliders(miauw);
            var ikuti = miauw.AddComponent<IkutiBola>();
            ikuti.SetTarget(bola.transform);

            Transform mataNormal = FindDeep(miauw.transform, "Mata_Normal");
            Transform mataSenang = FindDeep(miauw.transform, "Mata_Senang");
            Transform mataPanik = FindDeep(miauw.transform, "Mata_Panik");
            if (mataNormal != null) mataNormal.gameObject.SetActive(true);
            if (mataSenang != null) mataSenang.gameObject.SetActive(false);
            if (mataPanik != null) mataPanik.gameObject.SetActive(false);
        }

        // --- Input Provider ---
        GameObject inputGO = new GameObject("InputProvider");
        inputGO.transform.SetParent(persistRoot.transform);

        var inputProv = inputGO.AddComponent<InputProvider>();

        var playerAKbd = inputGO.AddComponent<KeyboardPlayerInput>();
        SetField(playerAKbd, "upKey", KeyCode.W);
        SetField(playerAKbd, "downKey", KeyCode.S);
        SetField(playerAKbd, "leftKey", KeyCode.A);
        SetField(playerAKbd, "rightKey", KeyCode.D);
        SetField(playerAKbd, "skillKey", KeyCode.Q);

        var playerBKbd = inputGO.AddComponent<KeyboardPlayerInput>();
        SetField(playerBKbd, "upKey", KeyCode.UpArrow);
        SetField(playerBKbd, "downKey", KeyCode.DownArrow);
        SetField(playerBKbd, "leftKey", KeyCode.LeftArrow);
        SetField(playerBKbd, "rightKey", KeyCode.RightArrow);
        SetField(playerBKbd, "skillKey", KeyCode.RightShift);

        SetField(inputProv, "playerAKeyboard", playerAKbd);
        SetField(inputProv, "playerBKeyboard", playerBKbd);
        SetField(inputProv, "mode", InputMode.Auto);

        // --- Serial Controller (Ardity) ---
        GameObject serialGO = new GameObject("SerialControllerManager");
        serialGO.transform.SetParent(persistRoot.transform);

        GameObject serial1GO = new GameObject("SerialPlayer1");
        serial1GO.transform.SetParent(serialGO.transform);
        var sc1 = serial1GO.AddComponent<SerialController>();
        sc1.portName = "COM3";
        sc1.baudRate = 115200;
        sc1.reconnectionDelay = 1000;
        sc1.maxUnreadMessages = 1;
        serial1GO.SetActive(false);

        GameObject serial2GO = new GameObject("SerialPlayer2");
        serial2GO.transform.SetParent(serialGO.transform);
        var sc2 = serial2GO.AddComponent<SerialController>();
        sc2.portName = "COM4";
        sc2.baudRate = 115200;
        sc2.reconnectionDelay = 1000;
        sc2.maxUnreadMessages = 1;
        serial2GO.SetActive(false);

        var serialMgr = serialGO.AddComponent<SerialControllerManager>();
        SetField(serialMgr, "serialPlayer1", sc1);
        SetField(serialMgr, "serialPlayer2", sc2);

        // Arduino inputs
        var playerAArduino = inputGO.AddComponent<ArduinoPlayerInput>();
        playerAArduino.SetSerialManager(serialMgr);
        playerAArduino.SetConfig(config);
        playerAArduino.SetPlayerId(1);

        var playerBArduino = inputGO.AddComponent<ArduinoPlayerInput>();
        playerBArduino.SetSerialManager(serialMgr);
        playerBArduino.SetConfig(config);
        playerBArduino.SetPlayerId(2);

        SetField(inputProv, "playerAArduino", playerAArduino);
        SetField(inputProv, "playerBArduino", playerBArduino);

        // Debug UI
        var debugUI = serialGO.AddComponent<ControllerDebugUI>();
        SetField(debugUI, "serialManager", serialMgr);
        SetField(debugUI, "arduinoA", playerAArduino);
        SetField(debugUI, "arduinoB", playerBArduino);

        // --- Managers ---
        GameObject scoreMgrGO = new GameObject("ScoreManager");
        scoreMgrGO.transform.SetParent(persistRoot.transform);
        var scoreMgr = scoreMgrGO.AddComponent<ScoreManager>();

        GameObject particleGO = new GameObject("ParticleEffects");
        particleGO.transform.SetParent(persistRoot.transform);
        var particleFx = particleGO.AddComponent<ParticleEffects>();

        // --- Game UI ---
        GameUI gameUI = InstantiateGameUI(persistRoot.transform);
        InstantiateGameFeedbacks(persistRoot.transform);
        gameUI.gameObject.SetActive(false);

        // --- RoundManager ---
        GameObject roundMgrGO = new GameObject("RoundManager");
        roundMgrGO.transform.SetParent(persistRoot.transform);
        var roundMgr = roundMgrGO.AddComponent<RoundManager>();
        SetField(roundMgr, "config", config);
        SetField(roundMgr, "ballController", ballCtrl);
        SetField(roundMgr, "inputProvider", inputProv);
        SetField(roundMgr, "scoreManager", scoreMgr);
        SetField(roundMgr, "gameUI", gameUI);
        SetField(roundMgr, "particleEffects", particleFx);
        SetField(roundMgr, "ballMatPlayerA", ballMatA);
        SetField(roundMgr, "ballMatPlayerB", ballMatB);

        // --- GameSceneLoader ---
        GameObject loaderGO = new GameObject("GameSceneLoader");
        loaderGO.transform.SetParent(persistRoot.transform);
        var loader = loaderGO.AddComponent<GameSceneLoader>();
        SetField(loader, "sceneConfig", sceneConfig);
        SetField(loader, "levelRegistry", registry);
        SetField(loader, "config", config);

        // Loading UI
        BuildLoadingUI(loaderGO.transform, loader);

        // --- EventSystem ---
        GameObject eventSystem = new GameObject("EventSystem");
        eventSystem.transform.SetParent(persistRoot.transform);
        eventSystem.AddComponent<UnityEngine.EventSystems.EventSystem>();
        eventSystem.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();

        // ==========================================================
        // SAVE
        // ==========================================================

        string sceneDir = "Assets/Scenes";
        EnsureDir(sceneDir);
        string scenePath = sceneDir + "/Bootstrapper.unity";
        EditorSceneManager.SaveScene(scene, scenePath);
        AssetDatabase.Refresh();

        Debug.Log("Bootstrapper scene built at " + scenePath);
    }

    static void BuildMainMenuScene()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // BootstrapChecker with SceneReference
        GameObject checker = new GameObject("BootstrapChecker");
        var bc = checker.AddComponent<BootstrapChecker>();
        SetSceneReferenceField(bc, "bootstrapperScene", "Assets/Scenes/Bootstrapper.unity");

        // Camera
        GameObject cam = new GameObject("Main Camera");
        cam.tag = "MainCamera";
        Camera camera = cam.AddComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.08f, 0.08f, 0.12f);
        camera.fieldOfView = 45f;
        cam.transform.position = new Vector3(0, 10, 0);
        cam.transform.rotation = Quaternion.Euler(90, 0, 0);
        cam.AddComponent<AudioListener>();

        // Menu Canvas
        GameObject canvasGO = new GameObject("MenuCanvas");
        Canvas canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;
        canvasGO.AddComponent<CanvasScaler>();
        canvasGO.AddComponent<GraphicRaycaster>();

        var scaler = canvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);

        // Title
        Text titleText = CreateUIText("Title", canvasGO.transform,
            new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1),
            new Vector2(600, 100), new Vector2(0, -80), 52, TextAnchor.MiddleCenter);
        titleText.text = "TAMIAUW RIVALS";
        titleText.color = new Color(1f, 0.85f, 0.3f);

        Text subtitleText = CreateUIText("Subtitle", canvasGO.transform,
            new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1),
            new Vector2(600, 40), new Vector2(0, -160), 20, TextAnchor.MiddleCenter);
        subtitleText.text = "Pilih Level untuk Mulai";
        subtitleText.color = new Color(0.8f, 0.8f, 0.8f);

        // Level button container
        GameObject container = new GameObject("LevelButtons");
        container.transform.SetParent(canvasGO.transform, false);
        RectTransform contRT = container.AddComponent<RectTransform>();
        contRT.anchorMin = new Vector2(0.5f, 0.5f);
        contRT.anchorMax = new Vector2(0.5f, 0.5f);
        contRT.pivot = new Vector2(0.5f, 0.5f);
        contRT.sizeDelta = new Vector2(400, 400);
        contRT.anchoredPosition = new Vector2(0, -30);

        var vlg = container.AddComponent<VerticalLayoutGroup>();
        vlg.spacing = 15;
        vlg.childAlignment = TextAnchor.UpperCenter;
        vlg.childControlWidth = true;
        vlg.childControlHeight = false;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        // Button prefab (template)
        GameObject btnPrefab = CreateButtonPrefab();

        // MainMenuUI
        var menuUI = canvasGO.AddComponent<MainMenuUI>();
        SetField(menuUI, "titleText", titleText);
        SetField(menuUI, "levelButtonContainer", container.transform);
        SetField(menuUI, "levelButtonPrefab", btnPrefab);

        // Background
        GameObject bg = new GameObject("Background");
        bg.transform.SetParent(canvasGO.transform, false);
        bg.transform.SetAsFirstSibling();
        RectTransform bgRT = bg.AddComponent<RectTransform>();
        bgRT.anchorMin = Vector2.zero;
        bgRT.anchorMax = Vector2.one;
        bgRT.sizeDelta = Vector2.zero;
        Image bgImg = bg.AddComponent<Image>();
        bgImg.color = new Color(0.08f, 0.08f, 0.12f);

        // Save
        string sceneDir = "Assets/Scenes";
        EnsureDir(sceneDir);
        string scenePath = sceneDir + "/MainMenu.unity";
        EditorSceneManager.SaveScene(scene, scenePath);
        AssetDatabase.Refresh();

        Debug.Log("MainMenu scene built at " + scenePath);
    }

    // ================================================================
    // Sync Build Settings (auto-detect all scenes in Assets/Scenes)
    // ================================================================

    [MenuItem("Tools/Maze Rivals/Sync Build Settings", priority = 50)]
    public static void SyncBuildSettings()
    {
        var scenes = new List<EditorBuildSettingsScene>();
        var knownPaths = new HashSet<string>();

        string bootstrapperPath = "Assets/Scenes/Bootstrapper.unity";
        if (File.Exists(bootstrapperPath))
        {
            scenes.Add(new EditorBuildSettingsScene(bootstrapperPath, true));
            knownPaths.Add(bootstrapperPath);
        }

        string[] guids = AssetDatabase.FindAssets("t:SceneAsset", new[] { "Assets/Scenes" });
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (!knownPaths.Contains(path))
            {
                scenes.Add(new EditorBuildSettingsScene(path, true));
                knownPaths.Add(path);
            }
        }

        EditorBuildSettings.scenes = scenes.ToArray();
        Debug.Log("Build Settings synced: " + scenes.Count + " scenes");
    }

    // ================================================================
    // GAME UI
    // ================================================================

    const string PunishmentSettingsPath = "Assets/MazeRivals/Config/TablePunishmentSettings.asset";
    public const string GameFeedbacksPrefabPath = "Assets/MazeRivals/Prefabs/GameFeedbacks.prefab";

    // Asset dibuat sekali; nilai yang sudah kamu tuning tidak pernah ditimpa.
    static void EnsurePunishmentSettings(GameConfig config)
    {
        var settings = AssetDatabase.LoadAssetAtPath<TablePunishmentSettings>(PunishmentSettingsPath);
        if (settings == null)
        {
            settings = ScriptableObject.CreateInstance<TablePunishmentSettings>();
            AssetDatabase.CreateAsset(settings, PunishmentSettingsPath);
        }
        if (config.punishment == null)
        {
            config.punishment = settings;
            EditorUtility.SetDirty(config);
        }
        AssetDatabase.SaveAssets();
    }

    // Prefab efek (MMF_Player, pendengar event, proxy getar meja) dibuat SEKALI. Edit prefab ini langsung;
    // builder tidak pernah menimpanya, sama seperti prefab HUD.
    static void InstantiateGameFeedbacks(Transform parent)
    {
        GameObject prefab = EnsureGameFeedbacksPrefab();
        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        instance.transform.SetParent(parent, false);
    }

    public static GameObject EnsureGameFeedbacksPrefab()
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(GameFeedbacksPrefabPath);
        if (prefab == null)
        {
            EnsureDir("Assets/MazeRivals/Prefabs");
            GameObject root = new GameObject("GameFeedbacks");

            GameObject table = new GameObject("TableFeedbacks");
            table.transform.SetParent(root.transform, false);
            table.AddComponent<TableEventListener>();

            GameObject shake = new GameObject("TableShakeSource");
            shake.transform.SetParent(table.transform, false);
            shake.AddComponent<TableShakeSource>();

            prefab = PrefabUtility.SaveAsPrefabAsset(root, GameFeedbacksPrefabPath);
            Object.DestroyImmediate(root);
            Debug.Log("Prefab efek dibuat di " + GameFeedbacksPrefabPath + ". Tambahkan MMF_Player di sini dan hubungkan ke TableEventListener.");
        }
        return prefab;
    }

    public const string GameUIPrefabPath = "Assets/MazeRivals/Prefabs/GameUI_Canvas.prefab";

    // Prefab HUD dibuat SEKALI dengan layout default. Setelah ada, builder tidak pernah menimpanya,
    // jadi HUD diedit langsung di prefab (bukan di instance Bootstrapper, yang dibuat ulang tiap build).
    static bool EnsureGameUIPrefabReady()
    {
        GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(GameUIPrefabPath);
        if (existing != null)
        {
            if (existing.GetComponentInChildren<GameUI>(true) != null) return true;
            EditorUtility.DisplayDialog("Prefab HUD tidak valid",
                "Prefab " + GameUIPrefabPath + " tidak punya komponen GameUI.", "OK");
            return false;
        }

        if (TMP_Settings.defaultFontAsset == null)
        {
            EditorUtility.DisplayDialog("TextMeshPro belum siap",
                "Impor dulu lewat Window > TextMeshPro > Import TMP Essential Resources, lalu jalankan build lagi.", "OK");
            return false;
        }

        EnsureDir("Assets/MazeRivals/Prefabs");
        GameUI built = BuildDefaultGameUI();
        PrefabUtility.SaveAsPrefabAsset(built.gameObject, GameUIPrefabPath);
        Object.DestroyImmediate(built.gameObject);
        Debug.Log("Prefab HUD default dibuat di " + GameUIPrefabPath + ". Edit prefab ini sesukamu; builder tidak akan menimpanya.");
        return true;
    }

    static GameUI InstantiateGameUI(Transform parent)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(GameUIPrefabPath);
        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        instance.transform.SetParent(parent, false);
        return instance.GetComponentInChildren<GameUI>(true);
    }

    static TextMeshProUGUI CreateTMPText(string name, Transform parent,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
        Vector2 size, Vector2 anchoredPos, int fontSize, TextAlignmentOptions alignment)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        RectTransform rt = go.AddComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = pivot;
        rt.sizeDelta = size;
        rt.anchoredPosition = anchoredPos;

        TextMeshProUGUI text = go.AddComponent<TextMeshProUGUI>();
        text.fontSize = fontSize;
        text.alignment = alignment;
        text.color = Color.white;
        text.enableWordWrapping = false;
        return text;
    }

    static GameUI BuildDefaultGameUI()
    {
        GameObject canvasGO = new GameObject("GameUI_Canvas");
        Canvas canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvasGO.AddComponent<CanvasScaler>();
        canvasGO.AddComponent<GraphicRaycaster>();

        var scaler = canvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);

        TextMeshProUGUI roundText = CreateTMPText("RoundText", canvasGO.transform,
            new Vector2(0, 1), new Vector2(0, 1), new Vector2(0.5f, 1),
            new Vector2(200, 40), new Vector2(110, -25), 22, TextAlignmentOptions.Left);
        roundText.text = "Ronde 1/4";

        TextMeshProUGUI timerText = CreateTMPText("TimerText", canvasGO.transform,
            new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1),
            new Vector2(120, 50), new Vector2(0, -30), 36, TextAlignmentOptions.Center);
        timerText.text = "60";

        TextMeshProUGUI scoreText = CreateTMPText("ScoreText", canvasGO.transform,
            new Vector2(1, 1), new Vector2(1, 1), new Vector2(0.5f, 1),
            new Vector2(300, 40), new Vector2(-160, -25), 22, TextAlignmentOptions.Right);
        scoreText.text = "Pemain A: 0  |  Pemain B: 0";

        TextMeshProUGUI livesText = CreateTMPText("LivesText", canvasGO.transform,
            new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1),
            new Vector2(250, 30), new Vector2(0, -70), 20, TextAlignmentOptions.Center);
        livesText.text = "Nyawa Miauw: 3";

        GameObject playerAPanel = CreateSidePanel("PlayerAPanel", canvasGO.transform,
            new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f),
            new Vector2(200, 100), new Vector2(10, 0), new Color(1, 0.5f, 0.1f, 0.3f));
        TextMeshProUGUI playerAText = CreateTMPText("PlayerAText", playerAPanel.transform,
            Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
            Vector2.zero, Vector2.zero, 16, TextAlignmentOptions.Center);
        playerAText.text = "PEMAIN A";
        var aRT = playerAText.GetComponent<RectTransform>();
        aRT.offsetMin = new Vector2(8, 5);
        aRT.offsetMax = new Vector2(-8, -5);

        GameObject playerBPanel = CreateSidePanel("PlayerBPanel", canvasGO.transform,
            new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f),
            new Vector2(200, 100), new Vector2(-10, 0), new Color(0.2f, 0.5f, 1, 0.3f));
        TextMeshProUGUI playerBText = CreateTMPText("PlayerBText", playerBPanel.transform,
            Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
            Vector2.zero, Vector2.zero, 16, TextAlignmentOptions.Center);
        playerBText.text = "PEMAIN B";
        var bRT = playerBText.GetComponent<RectTransform>();
        bRT.offsetMin = new Vector2(8, 5);
        bRT.offsetMax = new Vector2(-8, -5);

        TextMeshProUGUI trapCooldownText = CreateTMPText("TrapCooldownText", canvasGO.transform,
            new Vector2(0, 0), new Vector2(0, 0), new Vector2(0, 0),
            new Vector2(200, 40), new Vector2(110, 30), 20, TextAlignmentOptions.Left);
        trapCooldownText.text = "TRAP: Siap";
        trapCooldownText.color = Color.green;

        TextMeshProUGUI boostCooldownText = CreateTMPText("BoostCooldownText", canvasGO.transform,
            new Vector2(1, 0), new Vector2(1, 0), new Vector2(1, 0),
            new Vector2(200, 40), new Vector2(-110, 30), 20, TextAlignmentOptions.Right);
        boostCooldownText.text = "BOOST: Siap";
        boostCooldownText.color = Color.green;

        GameObject swapPanel = CreateFullPanel("SwapPanel", canvasGO.transform, new Color(0, 0, 0, 0.85f));
        TextMeshProUGUI swapText = CreateTMPText("SwapText", swapPanel.transform,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(700, 300), Vector2.zero, 32, TextAlignmentOptions.Center);

        GameObject matchEndPanel = CreateFullPanel("MatchEndPanel", canvasGO.transform, new Color(0, 0, 0.1f, 0.9f));
        TextMeshProUGUI matchEndText = CreateTMPText("MatchEndText", matchEndPanel.transform,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(700, 400), Vector2.zero, 30, TextAlignmentOptions.Center);

        swapPanel.SetActive(false);
        matchEndPanel.SetActive(false);

        GameUI gameUI = canvasGO.AddComponent<GameUI>();
        SetField(gameUI, "roundText", roundText);
        SetField(gameUI, "timerText", timerText);
        SetField(gameUI, "scoreText", scoreText);
        SetField(gameUI, "livesText", livesText);
        SetField(gameUI, "playerAPanel", playerAPanel);
        SetField(gameUI, "playerAText", playerAText);
        SetField(gameUI, "playerBPanel", playerBPanel);
        SetField(gameUI, "playerBText", playerBText);
        SetField(gameUI, "swapPanel", swapPanel);
        SetField(gameUI, "swapText", swapText);
        SetField(gameUI, "matchEndPanel", matchEndPanel);
        SetField(gameUI, "matchEndText", matchEndText);
        SetField(gameUI, "trapCooldownText", trapCooldownText);
        SetField(gameUI, "boostCooldownText", boostCooldownText);

        return gameUI;
    }

    // ================================================================
    // LOADING UI
    // ================================================================

    static void BuildLoadingUI(Transform parent, GameSceneLoader loader)
    {
        GameObject canvasGO = new GameObject("LoadingCanvas");
        canvasGO.transform.SetParent(parent);
        Canvas canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        canvasGO.AddComponent<CanvasScaler>();

        var scaler = canvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);

        GameObject panel = new GameObject("LoadingPanel");
        panel.transform.SetParent(canvasGO.transform, false);
        RectTransform panelRT = panel.AddComponent<RectTransform>();
        panelRT.anchorMin = Vector2.zero;
        panelRT.anchorMax = Vector2.one;
        panelRT.sizeDelta = Vector2.zero;
        Image panelImg = panel.AddComponent<Image>();
        panelImg.color = new Color(0.05f, 0.05f, 0.08f, 0.95f);

        Text loadText = CreateUIText("LoadingText", panel.transform,
            new Vector2(0.5f, 0.55f), new Vector2(0.5f, 0.55f), new Vector2(0.5f, 0.5f),
            new Vector2(400, 50), Vector2.zero, 28, TextAnchor.MiddleCenter);
        loadText.text = "Memuat...";

        GameObject barBg = new GameObject("BarBackground");
        barBg.transform.SetParent(panel.transform, false);
        RectTransform barBgRT = barBg.AddComponent<RectTransform>();
        barBgRT.anchorMin = new Vector2(0.3f, 0.45f);
        barBgRT.anchorMax = new Vector2(0.7f, 0.47f);
        barBgRT.sizeDelta = Vector2.zero;
        Image barBgImg = barBg.AddComponent<Image>();
        barBgImg.color = new Color(0.2f, 0.2f, 0.25f);

        GameObject barFill = new GameObject("BarFill");
        barFill.transform.SetParent(barBg.transform, false);
        RectTransform barFillRT = barFill.AddComponent<RectTransform>();
        barFillRT.anchorMin = Vector2.zero;
        barFillRT.anchorMax = Vector2.one;
        barFillRT.sizeDelta = Vector2.zero;
        Image barFillImg = barFill.AddComponent<Image>();
        barFillImg.color = new Color(1f, 0.85f, 0.3f);
        barFillImg.type = Image.Type.Filled;
        barFillImg.fillMethod = Image.FillMethod.Horizontal;
        barFillImg.fillAmount = 0f;

        SetField(loader, "loadingPanel", panel);
        SetField(loader, "loadingBar", barFillImg);
        SetField(loader, "loadingText", loadText);
    }

    // ================================================================
    // BUTTON PREFAB
    // ================================================================

    static GameObject CreateButtonPrefab()
    {
        string prefabDir = "Assets/MazeRivals/Prefabs";
        EnsureDir(prefabDir);
        string prefabPath = prefabDir + "/LevelButton.prefab";

        GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        if (existing != null) return existing;

        GameObject btnGO = new GameObject("LevelButton");
        RectTransform rt = btnGO.AddComponent<RectTransform>();
        rt.sizeDelta = new Vector2(350, 60);

        Image btnImg = btnGO.AddComponent<Image>();
        btnImg.color = new Color(0.2f, 0.35f, 0.55f);
        Button btn = btnGO.AddComponent<Button>();
        var colors = btn.colors;
        colors.highlightedColor = new Color(0.3f, 0.5f, 0.75f);
        colors.pressedColor = new Color(0.15f, 0.25f, 0.4f);
        btn.colors = colors;

        GameObject textGO = new GameObject("Text");
        textGO.transform.SetParent(btnGO.transform, false);
        RectTransform textRT = textGO.AddComponent<RectTransform>();
        textRT.anchorMin = Vector2.zero;
        textRT.anchorMax = Vector2.one;
        textRT.sizeDelta = Vector2.zero;
        Text text = textGO.AddComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = 24;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = Color.white;
        text.text = "Level";

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(btnGO, prefabPath);
        Object.DestroyImmediate(btnGO);
        return prefab;
    }

    // ================================================================
    // HELPERS
    // ================================================================

    static GameConfig GetOrCreateConfig()
    {
        string path = ConfigDir + "/GameConfig.asset";
        GameConfig config = AssetDatabase.LoadAssetAtPath<GameConfig>(path);
        if (config == null)
        {
            config = ScriptableObject.CreateInstance<GameConfig>();
            config.maxTiltAngle = 15f;
            AssetDatabase.CreateAsset(config, path);
            AssetDatabase.SaveAssets();
        }
        return config;
    }

    static LevelData GetOrCreateLevelData(string path, string name, string scenePath, Vector3 spawnPos)
    {
        LevelData data = AssetDatabase.LoadAssetAtPath<LevelData>(path);
        if (data == null)
        {
            data = ScriptableObject.CreateInstance<LevelData>();
            data.levelName = name;
            data.ballSpawnPosition = spawnPos;
            AssetDatabase.CreateAsset(data, path);
        }

        SetSceneReferenceField(data, "scene", scenePath);
        EditorUtility.SetDirty(data);
        AssetDatabase.SaveAssets();
        return data;
    }

    static LevelRegistry GetOrCreateRegistry(string path, LevelData[] levels)
    {
        LevelRegistry reg = GetOrCreateRegistry(path);
        foreach (var level in levels)
            RegisterLevel(reg, level);
        return reg;
    }

    public static LevelRegistry GetOrCreateRegistry(string path)
    {
        LevelRegistry reg = AssetDatabase.LoadAssetAtPath<LevelRegistry>(path);
        if (reg == null)
        {
            reg = ScriptableObject.CreateInstance<LevelRegistry>();
            reg.levels = new LevelData[0];
            AssetDatabase.CreateAsset(reg, path);
            AssetDatabase.SaveAssets();
        }
        return reg;
    }

    public static void RegisterLevel(LevelRegistry reg, LevelData level)
    {
        var list = new List<LevelData>(reg.levels ?? new LevelData[0]);
        list.RemoveAll(l => l == null);
        if (!list.Contains(level))
            list.Add(level);
        reg.levels = list.ToArray();
        EditorUtility.SetDirty(reg);
        AssetDatabase.SaveAssets();
    }

    static SceneConfig GetOrCreateSceneConfig(string path)
    {
        SceneConfig sc = AssetDatabase.LoadAssetAtPath<SceneConfig>(path);
        if (sc == null)
        {
            sc = ScriptableObject.CreateInstance<SceneConfig>();
            AssetDatabase.CreateAsset(sc, path);
        }

        SetSceneReferenceField(sc, "bootstrapperScene", "Assets/Scenes/Bootstrapper.unity");
        SetSceneReferenceField(sc, "mainMenuScene", "Assets/Scenes/MainMenu.unity");
        EditorUtility.SetDirty(sc);
        AssetDatabase.SaveAssets();
        return sc;
    }

    static void SetSceneReferenceField(object obj, string fieldName, string scenePath)
    {
        string guid = AssetDatabase.AssetPathToGUID(scenePath);
        if (string.IsNullOrEmpty(guid))
        {
            Debug.LogWarning("Scene not found for SceneReference: " + scenePath);
            return;
        }

        var field = obj.GetType().GetField(fieldName,
            System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        if (field == null) return;

        var sceneRef = field.GetValue(obj);
        if (sceneRef == null)
        {
            sceneRef = new SceneReference();
            field.SetValue(obj, sceneRef);
        }

        var guidField = typeof(SceneReference).GetField("guid",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        if (guidField != null)
            guidField.SetValue(sceneRef, guid);

        field.SetValue(obj, sceneRef);
    }

    static Text CreateUIText(string name, Transform parent,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
        Vector2 size, Vector2 anchoredPos, int fontSize, TextAnchor alignment)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        RectTransform rt = go.AddComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = pivot;
        rt.sizeDelta = size;
        rt.anchoredPosition = anchoredPos;

        Text text = go.AddComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = fontSize;
        text.alignment = alignment;
        text.color = Color.white;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        return text;
    }

    static GameObject CreateSidePanel(string name, Transform parent,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
        Vector2 size, Vector2 anchoredPos, Color bgColor)
    {
        GameObject panel = new GameObject(name);
        panel.transform.SetParent(parent, false);
        RectTransform rt = panel.AddComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = pivot;
        rt.sizeDelta = size;
        rt.anchoredPosition = anchoredPos;
        Image img = panel.AddComponent<Image>();
        img.color = bgColor;
        return panel;
    }

    static GameObject CreateFullPanel(string name, Transform parent, Color color)
    {
        GameObject panel = new GameObject(name);
        panel.transform.SetParent(parent, false);
        RectTransform rt = panel.AddComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.sizeDelta = Vector2.zero;
        Image img = panel.AddComponent<Image>();
        img.color = color;
        return panel;
    }

    static Material GetOrCreateMaterial(string path, Color color)
    {
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Standard"));
            mat.color = color;
            AssetDatabase.CreateAsset(mat, path);
        }
        return mat;
    }

    static PhysicMaterial GetOrCreatePhysMat(string path,
        float dynFriction, float staticFriction, float bounciness,
        PhysicMaterialCombine frictionCombine, PhysicMaterialCombine bounceCombine)
    {
        PhysicMaterial pm = AssetDatabase.LoadAssetAtPath<PhysicMaterial>(path);
        if (pm == null)
        {
            pm = new PhysicMaterial(Path.GetFileNameWithoutExtension(path));
            AssetDatabase.CreateAsset(pm, path);
        }
        pm.dynamicFriction = dynFriction;
        pm.staticFriction = staticFriction;
        pm.bounciness = bounciness;
        pm.frictionCombine = frictionCombine;
        pm.bounceCombine = bounceCombine;
        EditorUtility.SetDirty(pm);
        return pm;
    }

    static void SetField(object obj, string fieldName, object value)
    {
        var field = obj.GetType().GetField(fieldName,
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        if (field != null) field.SetValue(obj, value);
    }

    static void EnsureDir(string path)
    {
        if (!Directory.Exists(path))
            Directory.CreateDirectory(path);
    }

    static void EnsureTagExists(string tag)
    {
        var asset = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
        if (asset == null || asset.Length == 0) return;
        SerializedObject tagManager = new SerializedObject(asset[0]);
        SerializedProperty tags = tagManager.FindProperty("tags");
        for (int i = 0; i < tags.arraySize; i++)
            if (tags.GetArrayElementAtIndex(i).stringValue == tag) return;
        tags.InsertArrayElementAtIndex(tags.arraySize);
        tags.GetArrayElementAtIndex(tags.arraySize - 1).stringValue = tag;
        tagManager.ApplyModifiedProperties();
    }

    static Transform FindDeep(Transform parent, string name)
    {
        foreach (Transform child in parent)
        {
            if (child.name == name) return child;
            Transform found = FindDeep(child, name);
            if (found != null) return found;
        }
        return null;
    }

    static void RemoveAllColliders(GameObject go)
    {
        foreach (var col in go.GetComponentsInChildren<Collider>())
            Object.DestroyImmediate(col);
    }
}
