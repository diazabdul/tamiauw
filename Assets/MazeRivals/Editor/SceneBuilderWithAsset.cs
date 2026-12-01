using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;

public class SceneBuilderWithAsset
{
    const string MeshDir = "Assets/Mesh/";
    const string MatDir = "Assets/MazeRivals/Materials";
    const string ConfigDir = "Assets/MazeRivals/Config";
    const string PhysMatDir = "Assets/MazeRivals/PhysicMaterials";

    [MenuItem("Tools/Maze Rivals/Build Scene With Asset")]
    static void BuildScene()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        EnsureTagExists("Ball");
        EnsureDir(MatDir);
        EnsureDir(ConfigDir);
        EnsureDir(PhysMatDir);

        // --- GameConfig ---
        string configPath = ConfigDir + "/GameConfig.asset";
        GameConfig config = AssetDatabase.LoadAssetAtPath<GameConfig>(configPath);
        if (config == null)
        {
            config = ScriptableObject.CreateInstance<GameConfig>();
            config.maxTiltAngle = 15f;
            AssetDatabase.CreateAsset(config, configPath);
            AssetDatabase.SaveAssets();
        }

        // --- Physic Materials ---
        PhysicMaterial pmBola = GetOrCreatePhysMat(PhysMatDir + "/PM_Bola.physicMaterial",
            0.4f, 0.4f, 0f, PhysicMaterialCombine.Average, PhysicMaterialCombine.Minimum);
        PhysicMaterial pmTaplak = GetOrCreatePhysMat(PhysMatDir + "/PM_Taplak.physicMaterial",
            0.5f, 0.5f, 0f, PhysicMaterialCombine.Average, PhysicMaterialCombine.Minimum);
        PhysicMaterial pmPagar = GetOrCreatePhysMat(PhysMatDir + "/PM_Pagar.physicMaterial",
            0.1f, 0.1f, 0.5f, PhysicMaterialCombine.Minimum, PhysicMaterialCombine.Maximum);

        // --- Visual Materials ---
        Material ballMatA = GetOrCreateMaterial(MatDir + "/BallMatPlayerA.mat", new Color(1f, 0.5f, 0.1f));
        Material ballMatB = GetOrCreateMaterial(MatDir + "/BallMatPlayerB.mat", new Color(0.2f, 0.5f, 1f));

        // ==========================================================
        // LINGKUNGAN
        // ==========================================================

        GameObject lingkungan = new GameObject("Lingkungan");

        // Lantai
        GameObject lantai = GameObject.CreatePrimitive(PrimitiveType.Plane);
        lantai.name = "Lantai";
        lantai.transform.SetParent(lingkungan.transform);
        lantai.transform.localPosition = Vector3.zero;
        lantai.transform.localScale = new Vector3(8, 1, 6);
        var lantaiMat = GetOrCreateMaterial(MatDir + "/LantaiMat.mat", new Color(0.76f, 0.7f, 0.6f));
        lantai.GetComponent<Renderer>().sharedMaterial = lantaiMat;

        // Directional Light
        GameObject light = new GameObject("Directional Light");
        light.transform.SetParent(lingkungan.transform);
        Light l = light.AddComponent<Light>();
        l.type = LightType.Directional;
        l.intensity = 1.1f;
        l.shadows = LightShadows.Soft;
        light.transform.position = new Vector3(0, 20, 0);
        light.transform.rotation = Quaternion.Euler(50, -30, 0);

        // Main Camera
        GameObject cam = new GameObject("Main Camera");
        cam.tag = "MainCamera";
        cam.transform.SetParent(lingkungan.transform);
        Camera camera = cam.AddComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.15f, 0.15f, 0.2f);
        camera.fieldOfView = 45f;
        cam.transform.position = new Vector3(0, 30, 18);
        cam.transform.rotation = Quaternion.Euler(53, 180, 0);

        // ==========================================================
        // MEJA_KAKI (terpisah, tidak ikut miring)
        // ==========================================================

        GameObject mejaKaki = new GameObject("Meja_Kaki");
        mejaKaki.transform.position = new Vector3(0, 6, 0);
        // Kaki akan diambil dari Meja_Kayu nanti jika ada child bernama Meja_Kaki

        // ==========================================================
        // MEJA PIVOT (semua yang ikut miring)
        // ==========================================================

        GameObject mejaPivot = new GameObject("MejaPivot");
        mejaPivot.transform.position = new Vector3(0, 6, 0);
        Rigidbody pivotRb = mejaPivot.AddComponent<Rigidbody>();
        pivotRb.isKinematic = true;
        pivotRb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
        var tableCtrl = mejaPivot.AddComponent<TableController>();
        SetField(tableCtrl, "config", config);

        // --- Meja_Kayu ---
        GameObject mejaKayuPrefab = LoadFBX("Meja_Kayu.fbx");
        if (mejaKayuPrefab != null)
        {
            GameObject mejaKayu = InstantiateFBX(mejaKayuPrefab, mejaPivot.transform, Vector3.zero, Quaternion.identity, Vector3.one);
            mejaKayu.name = "Meja_Kayu";

            // Pindahkan child Meja_Kaki ke root jika ada
            Transform kakiChild = mejaKayu.transform.Find("Meja_Kaki");
            if (kakiChild != null)
            {
                kakiChild.SetParent(mejaKaki.transform, false);
            }

            // Mesh Collider di Meja_Papan jika ada
            Transform papan = FindDeep(mejaKayu.transform, "Meja_Papan");
            if (papan != null)
            {
                var mc = papan.gameObject.AddComponent<MeshCollider>();
                mc.convex = false;
                MeshFilter mf = papan.GetComponent<MeshFilter>();
                if (mf != null) mc.sharedMesh = mf.sharedMesh;
            }
        }

        // --- Taplak ---
        GameObject taplakPrefab = LoadFBX("Taplak.fbx");
        if (taplakPrefab != null)
        {
            GameObject taplak = InstantiateFBX(taplakPrefab, mejaPivot.transform, Vector3.zero, Quaternion.identity, Vector3.one);
            taplak.name = "Taplak";
            AddMeshCollidersRecursive(taplak, pmTaplak);
        }

        // --- Pagar_Level1 ---
        GameObject pagarPrefab = LoadFBX("Pagar_Level1.fbx");
        if (pagarPrefab != null)
        {
            GameObject pagar = InstantiateFBX(pagarPrefab, mejaPivot.transform, Vector3.zero, Quaternion.identity, Vector3.one);
            pagar.name = "Pagar_Level1";
            AddBoxCollidersToRenderers(pagar, pmPagar);
        }

        // --- Mangkuk_Ikan (di Titik_Finish) ---
        Vector3 finishPos = new Vector3(-11.08f, 0, 0);
        GameObject mangkukPrefab = LoadFBX("Mangkuk_Ikan.fbx");
        if (mangkukPrefab != null)
        {
            GameObject mangkuk = InstantiateFBX(mangkukPrefab, mejaPivot.transform, finishPos, Quaternion.identity, Vector3.one);
            mangkuk.name = "Mangkuk_Ikan";

            // Ganti ikan bawaan dengan Ikan.fbx
            GameObject ikanPrefab = LoadFBX("Ikan.fbx");
            if (ikanPrefab != null)
            {
                // Nonaktifkan ikan bawaan jika ada
                Transform ikanBawaan = FindDeep(mangkuk.transform, "Ikan");
                if (ikanBawaan != null)
                    ikanBawaan.gameObject.SetActive(false);

                GameObject ikan = InstantiateFBX(ikanPrefab, mangkuk.transform,
                    new Vector3(-0.05f, 0.5f, 0), Quaternion.Euler(0, 90, 0), Vector3.one);
                ikan.name = "Ikan_Mandiri";
            }
        }

        // --- Zona Finish (trigger) ---
        GameObject zonaFinish = new GameObject("Zona_Finish");
        zonaFinish.transform.SetParent(mejaPivot.transform);
        zonaFinish.transform.localPosition = new Vector3(-11.08f, 0.5f, 0);
        BoxCollider finishCol = zonaFinish.AddComponent<BoxCollider>();
        finishCol.isTrigger = true;
        finishCol.size = new Vector3(1.85f, 1f, 11.08f);
        zonaFinish.AddComponent<FinishZone>();

        // --- Trigger Lubang (di bawah permukaan) ---
        CreateHoleTrigger("Trigger_Lubang_1", mejaPivot.transform, new Vector3(1.85f, -0.6f, -2.54f), 0.8f);
        CreateHoleTrigger("Trigger_Lubang_2", mejaPivot.transform, new Vector3(1.85f, -0.6f, 2.54f), 0.8f);
        CreateHoleTrigger("Trigger_Lubang_3", mejaPivot.transform, new Vector3(-5.31f, -0.6f, 0), 0.9f);

        // ==========================================================
        // BOLA_MIAUW (Rigidbody, bukan child MejaPivot)
        // ==========================================================

        Vector3 ballStartPos = new Vector3(10.62f, 6.5f, 0);

        GameObject bolaMiauwPrefab = LoadFBX("Bola_Miauw.fbx");
        GameObject bolaMiauw;
        if (bolaMiauwPrefab != null)
        {
            bolaMiauw = InstantiateFBX(bolaMiauwPrefab, null, ballStartPos, Quaternion.identity, Vector3.one);
            bolaMiauw.name = "Bola_Miauw";
        }
        else
        {
            bolaMiauw = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            bolaMiauw.name = "Bola_Miauw";
            bolaMiauw.transform.position = ballStartPos;
        }

        bolaMiauw.tag = "Ball";

        // Sphere Collider
        SphereCollider ballSC = bolaMiauw.GetComponent<SphereCollider>();
        if (ballSC == null) ballSC = bolaMiauw.AddComponent<SphereCollider>();
        ballSC.radius = 0.5f;
        ballSC.sharedMaterial = pmBola;

        // Rigidbody + BallController
        Rigidbody ballRb = bolaMiauw.GetComponent<Rigidbody>();
        if (ballRb == null) ballRb = bolaMiauw.AddComponent<Rigidbody>();
        ballRb.mass = 1f;
        ballRb.drag = 0.3f;
        ballRb.angularDrag = 0.5f;
        ballRb.interpolation = RigidbodyInterpolation.Interpolate;
        ballRb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

        var ballCtrl = bolaMiauw.AddComponent<BallController>();
        SetField(ballCtrl, "config", config);
        SetField(ballCtrl, "tableTransform", mejaPivot.transform);

        // ==========================================================
        // MIAUW (karakter, mengikuti bola)
        // ==========================================================

        GameObject miauwPrefab = LoadFBX("Miauw.fbx");
        IkutiBola ikutiBola = null;
        if (miauwPrefab != null)
        {
            GameObject miauw = InstantiateFBX(miauwPrefab, null, ballStartPos, Quaternion.Euler(0, -90, 0), Vector3.one);
            miauw.name = "Miauw";
            RemoveAllColliders(miauw);
            ikutiBola = miauw.AddComponent<IkutiBola>();
            ikutiBola.SetTarget(bolaMiauw.transform);

            // Aktifkan Mata_Normal, nonaktifkan yang lain
            Transform mataNormal = FindDeep(miauw.transform, "Mata_Normal");
            Transform mataSenang = FindDeep(miauw.transform, "Mata_Senang");
            Transform mataPanik = FindDeep(miauw.transform, "Mata_Panik");
            if (mataNormal != null) mataNormal.gameObject.SetActive(true);
            if (mataSenang != null) mataSenang.gameObject.SetActive(false);
            if (mataPanik != null) mataPanik.gameObject.SetActive(false);
        }

        // ==========================================================
        // TAMY (karakter animasi, berdiri di samping meja)
        // ==========================================================

        GameObject tamyPrefab = LoadFBX("Tamy.fbx");
        if (tamyPrefab != null)
        {
            GameObject tamy = InstantiateFBX(tamyPrefab, null,
                new Vector3(-16.3f, 0, 0), Quaternion.Euler(0, 90, 0), Vector3.one * 5.45f);
            tamy.name = "Tamy";
            RemoveAllColliders(tamy);
        }

        // ==========================================================
        // ZONA_JATUH (catch-all di bawah meja)
        // ==========================================================

        GameObject zonaJatuh = new GameObject("Zona_Jatuh");
        zonaJatuh.transform.position = new Vector3(0, 3, 0);
        BoxCollider jatuhCol = zonaJatuh.AddComponent<BoxCollider>();
        jatuhCol.isTrigger = true;
        jatuhCol.size = new Vector3(80, 1, 60);
        zonaJatuh.AddComponent<FallZone>();

        // ==========================================================
        // DEKORASI (di lantai, sisi +X)
        // ==========================================================

        GameObject dekorasi = new GameObject("Dekorasi");

        TryPlaceDecor("Piring.fbx", dekorasi.transform, new Vector3(17, 0, 3.5f), Quaternion.Euler(0, 20, 0), Vector3.one);
        TryPlaceDecor("Cangkir.fbx", dekorasi.transform, new Vector3(18.5f, 0, 8), Quaternion.Euler(0, -20, 0), Vector3.one);
        TryPlaceDecor("Sendok.fbx", dekorasi.transform, new Vector3(15.5f, 0, 9), Quaternion.Euler(0, 35, 0), Vector3.one);

        // ==========================================================
        // INPUT PROVIDER
        // ==========================================================

        GameObject inputGO = new GameObject("InputProvider");
        var inputProv = inputGO.AddComponent<InputProvider>();

        // Keyboard inputs (fallback)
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

        // ==========================================================
        // SERIAL CONTROLLER (Ardity) + MANAGER
        // ==========================================================

        GameObject serialGO = new GameObject("SerialControllerManager");

        // Ardity SerialController untuk Player 1
        GameObject serial1GO = new GameObject("SerialPlayer1");
        serial1GO.transform.SetParent(serialGO.transform);
        var sc1 = serial1GO.AddComponent<SerialController>();
        sc1.portName = "COM3";
        sc1.baudRate = 115200;
        sc1.reconnectionDelay = 1000;
        sc1.maxUnreadMessages = 1;
        serial1GO.SetActive(false);  // nonaktif default, aktifkan manual di Inspector

        // Ardity SerialController untuk Player 2
        GameObject serial2GO = new GameObject("SerialPlayer2");
        serial2GO.transform.SetParent(serialGO.transform);
        var sc2 = serial2GO.AddComponent<SerialController>();
        sc2.portName = "COM4";
        sc2.baudRate = 115200;
        sc2.reconnectionDelay = 1000;
        sc2.maxUnreadMessages = 1;
        serial2GO.SetActive(false);  // nonaktif default, aktifkan manual di Inspector

        var serialMgr = serialGO.AddComponent<SerialControllerManager>();
        SetField(serialMgr, "serialPlayer1", sc1);
        SetField(serialMgr, "serialPlayer2", sc2);

        var debugUI = serialGO.AddComponent<ControllerDebugUI>();
        SetField(debugUI, "serialManager", serialMgr);

        // Set mode Auto agar otomatis fallback
        SetField(inputProv, "mode", InputMode.Auto);

        // Arduino inputs (per player)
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
        SetField(debugUI, "arduinoA", playerAArduino);
        SetField(debugUI, "arduinoB", playerBArduino);

        // ==========================================================
        // MANAGERS
        // ==========================================================

        GameObject scoreMgrGO = new GameObject("ScoreManager");
        var scoreMgr = scoreMgrGO.AddComponent<ScoreManager>();

        GameObject particleGO = new GameObject("ParticleEffects");
        var particleFx = particleGO.AddComponent<ParticleEffects>();

        // UI
        GameUI gameUI = BuildUI();

        // RoundManager
        GameObject roundMgrGO = new GameObject("RoundManager");
        var roundMgr = roundMgrGO.AddComponent<RoundManager>();
        SetField(roundMgr, "config", config);
        SetField(roundMgr, "ballController", ballCtrl);
        SetField(roundMgr, "tableController", tableCtrl);
        SetField(roundMgr, "inputProvider", inputProv);
        SetField(roundMgr, "scoreManager", scoreMgr);
        SetField(roundMgr, "gameUI", gameUI);
        SetField(roundMgr, "particleEffects", particleFx);
        SetField(roundMgr, "ballMatPlayerA", ballMatA);
        SetField(roundMgr, "ballMatPlayerB", ballMatB);
        roundMgr.SetBallStartPosition(ballStartPos);

        // GameBootstrap
        GameObject bootstrap = new GameObject("GameBootstrap");
        var boot = bootstrap.AddComponent<GameBootstrap>();
        SetField(boot, "inputProvider", inputProv);
        SetField(boot, "tableController", tableCtrl);
        SetField(boot, "ballController", ballCtrl);
        SetField(boot, "roundManager", roundMgr);

        // ==========================================================
        // SAVE
        // ==========================================================

        string sceneDir = "Assets/Scenes";
        EnsureDir(sceneDir);
        string scenePath = sceneDir + "/Arena1_MejaDapur.unity";
        EditorSceneManager.SaveScene(scene, scenePath);
        AssetDatabase.Refresh();

        Debug.Log("Arena Meja Dapur scene built at " + scenePath);
    }

    // ================================================================
    // HELPER: FBX loading
    // ================================================================

    static GameObject LoadFBX(string fileName)
    {
        return AssetDatabase.LoadAssetAtPath<GameObject>(MeshDir + fileName);
    }

    static GameObject InstantiateFBX(GameObject prefab, Transform parent, Vector3 localPos, Quaternion localRot, Vector3 scale)
    {
        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        if (parent != null)
            instance.transform.SetParent(parent, false);
        instance.transform.localPosition = localPos;
        instance.transform.localRotation = localRot;
        instance.transform.localScale = scale;
        return instance;
    }

    static void TryPlaceDecor(string fileName, Transform parent, Vector3 pos, Quaternion rot, Vector3 scale)
    {
        GameObject prefab = LoadFBX(fileName);
        if (prefab == null) return;
        GameObject instance = InstantiateFBX(prefab, parent, pos, rot, scale);
        RemoveAllColliders(instance);
    }

    // ================================================================
    // HELPER: Colliders
    // ================================================================

    static void CreateHoleTrigger(string name, Transform parent, Vector3 localPos, float radius)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent);
        go.transform.localPosition = localPos;
        SphereCollider sc = go.AddComponent<SphereCollider>();
        sc.isTrigger = true;
        sc.radius = radius;
        go.AddComponent<FallZone>();
    }

    static void AddMeshCollidersRecursive(GameObject root, PhysicMaterial mat)
    {
        foreach (var mf in root.GetComponentsInChildren<MeshFilter>())
        {
            if (mf.sharedMesh == null) continue;
            if (mf.GetComponent<Collider>() != null) continue;
            MeshCollider mc = mf.gameObject.AddComponent<MeshCollider>();
            mc.convex = false;
            mc.sharedMesh = mf.sharedMesh;
            if (mat != null) mc.sharedMaterial = mat;
        }
    }

    static void AddBoxCollidersToRenderers(GameObject root, PhysicMaterial mat)
    {
        foreach (var r in root.GetComponentsInChildren<Renderer>())
        {
            if (r.GetComponent<Collider>() != null) continue;
            // Hanya tambah ke objek yang namanya mengandung "Pagar" (bukan tiang)
            if (!r.gameObject.name.Contains("Pagar") || r.gameObject.name.Contains("Tiang"))
                continue;
            BoxCollider bc = r.gameObject.AddComponent<BoxCollider>();
            if (mat != null) bc.sharedMaterial = mat;
        }
    }

    static void RemoveAllColliders(GameObject go)
    {
        foreach (var col in go.GetComponentsInChildren<Collider>())
            Object.DestroyImmediate(col);
    }

    // ================================================================
    // HELPER: Transform search
    // ================================================================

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

    // ================================================================
    // HELPER: Materials
    // ================================================================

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

    // ================================================================
    // HELPER: UI (sama seperti SceneBuilder, dengan panel pemain)
    // ================================================================

    static GameUI BuildUI()
    {
        GameObject canvasGO = new GameObject("Canvas");
        Canvas canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvasGO.AddComponent<CanvasScaler>();
        canvasGO.AddComponent<GraphicRaycaster>();

        var scaler = canvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

        Text roundText = CreateUIText("RoundText", canvasGO.transform,
            new Vector2(0, 1), new Vector2(0, 1), new Vector2(0.5f, 1),
            new Vector2(200, 40), new Vector2(110, -25), 22, TextAnchor.MiddleLeft);
        roundText.text = "Ronde 1/4";

        Text timerText = CreateUIText("TimerText", canvasGO.transform,
            new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1),
            new Vector2(120, 50), new Vector2(0, -30), 36, TextAnchor.MiddleCenter);
        timerText.text = "60";

        Text scoreText = CreateUIText("ScoreText", canvasGO.transform,
            new Vector2(1, 1), new Vector2(1, 1), new Vector2(0.5f, 1),
            new Vector2(300, 40), new Vector2(-160, -25), 22, TextAnchor.MiddleRight);
        scoreText.text = "Pemain A: 0  |  Pemain B: 0";

        Text livesText = CreateUIText("LivesText", canvasGO.transform,
            new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1),
            new Vector2(250, 30), new Vector2(0, -70), 20, TextAnchor.MiddleCenter);
        livesText.text = "Nyawa Miauw: 3";

        // Player panels
        GameObject playerAPanel = CreateSidePanel("PlayerAPanel", canvasGO.transform,
            new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f),
            new Vector2(200, 100), new Vector2(10, 0), new Color(1, 0.5f, 0.1f, 0.3f));

        Text playerAText = CreateUIText("PlayerAText", playerAPanel.transform,
            Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
            Vector2.zero, Vector2.zero, 16, TextAnchor.MiddleCenter);
        playerAText.text = "PEMAIN A\nTamy (MEJA)\nWASD + Q";
        var aRT = playerAText.GetComponent<RectTransform>();
        aRT.offsetMin = new Vector2(8, 5);
        aRT.offsetMax = new Vector2(-8, -5);

        GameObject playerBPanel = CreateSidePanel("PlayerBPanel", canvasGO.transform,
            new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f),
            new Vector2(200, 100), new Vector2(-10, 0), new Color(0.2f, 0.5f, 1, 0.3f));

        Text playerBText = CreateUIText("PlayerBText", playerBPanel.transform,
            Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
            Vector2.zero, Vector2.zero, 16, TextAnchor.MiddleCenter);
        playerBText.text = "PEMAIN B\nMiauw (BOLA)\nPanah + RShift";
        var bRT = playerBText.GetComponent<RectTransform>();
        bRT.offsetMin = new Vector2(8, 5);
        bRT.offsetMax = new Vector2(-8, -5);

        // Cooldowns
        Text trapCooldownText = CreateUIText("TrapCooldownText", canvasGO.transform,
            new Vector2(0, 0), new Vector2(0, 0), new Vector2(0, 0),
            new Vector2(200, 40), new Vector2(110, 30), 20, TextAnchor.MiddleLeft);
        trapCooldownText.text = "TRAP: Siap";
        trapCooldownText.color = Color.green;

        Text boostCooldownText = CreateUIText("BoostCooldownText", canvasGO.transform,
            new Vector2(1, 0), new Vector2(1, 0), new Vector2(1, 0),
            new Vector2(200, 40), new Vector2(-110, 30), 20, TextAnchor.MiddleRight);
        boostCooldownText.text = "BOOST: Siap";
        boostCooldownText.color = Color.green;

        // Swap/end panels
        GameObject swapPanel = CreateFullPanel("SwapPanel", canvasGO.transform, new Color(0, 0, 0, 0.85f));
        Text swapText = CreateUIText("SwapText", swapPanel.transform,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(700, 300), Vector2.zero, 32, TextAnchor.MiddleCenter);
        swapText.text = "";

        GameObject matchEndPanel = CreateFullPanel("MatchEndPanel", canvasGO.transform, new Color(0, 0, 0.1f, 0.9f));
        Text matchEndText = CreateUIText("MatchEndText", matchEndPanel.transform,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(700, 400), Vector2.zero, 30, TextAnchor.MiddleCenter);
        matchEndText.text = "";

        swapPanel.SetActive(false);
        matchEndPanel.SetActive(false);

        // EventSystem
        GameObject eventSystem = new GameObject("EventSystem");
        eventSystem.AddComponent<UnityEngine.EventSystems.EventSystem>();
        eventSystem.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();

        // GameUI component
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
    // HELPER: UI building blocks
    // ================================================================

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

    // ================================================================
    // HELPER: Reflection & Tags
    // ================================================================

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
}
