using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;
using System.Collections.Generic;

public class SceneBuilder
{
    struct HoleRect
    {
        public float xMin, xMax, zMin, zMax;
        public HoleRect(float cx, float cz, float w, float h)
        {
            xMin = cx - w / 2f; xMax = cx + w / 2f;
            zMin = cz - h / 2f; zMax = cz + h / 2f;
        }
    }

    [MenuItem("Tools/Maze Rivals/Build Prototype Scene")]
    static void BuildScene()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        EnsureTagExists("Ball");

        // --- GameConfig asset ---
        string configDir = "Assets/MazeRivals/Config";
        string configPath = configDir + "/GameConfig.asset";
        if (!Directory.Exists(configDir))
            Directory.CreateDirectory(configDir);

        GameConfig config = AssetDatabase.LoadAssetAtPath<GameConfig>(configPath);
        if (config == null)
        {
            config = ScriptableObject.CreateInstance<GameConfig>();
            AssetDatabase.CreateAsset(config, configPath);
            AssetDatabase.SaveAssets();
        }
        else
        {
            var so = new SerializedObject(config);
            var livesProp = so.FindProperty("ballLives");
            if (livesProp != null && livesProp.intValue == 0)
            {
                livesProp.intValue = 3;
                so.FindProperty("respawnDelay").floatValue = 1f;
                so.FindProperty("roundDuration").floatValue = 60f;
                so.ApplyModifiedPropertiesWithoutUndo();
                AssetDatabase.SaveAssets();
            }
        }

        // --- PhysicMaterial for icy zone ---
        string matDir = "Assets/MazeRivals/Materials";
        if (!Directory.Exists(matDir))
            Directory.CreateDirectory(matDir);

        string icyPhysMatPath = matDir + "/IcyPhysMat.physicMaterial";
        PhysicMaterial icyPhysMat = AssetDatabase.LoadAssetAtPath<PhysicMaterial>(icyPhysMatPath);
        if (icyPhysMat == null)
        {
            icyPhysMat = new PhysicMaterial("IcyPhysMat");
            icyPhysMat.dynamicFriction = 0.02f;
            icyPhysMat.staticFriction = 0.02f;
            icyPhysMat.frictionCombine = PhysicMaterialCombine.Minimum;
            AssetDatabase.CreateAsset(icyPhysMat, icyPhysMatPath);
        }

        // --- Materials ---
        Material floorMat = GetOrCreateMaterial(matDir + "/FloorMat.mat", new Color(0.7f, 0.7f, 0.7f));
        Material wallMat = GetOrCreateMaterial(matDir + "/WallMat.mat", new Color(0.3f, 0.3f, 0.4f));
        Material finishMat = GetOrCreateMaterial(matDir + "/FinishMat.mat", new Color(0f, 1f, 0.3f));
        Material holeMat = GetOrCreateMaterial(matDir + "/HoleMat.mat", new Color(0.02f, 0.02f, 0.02f));
        Material holeRimMat = GetOrCreateMaterial(matDir + "/HoleRimMat.mat", new Color(0.6f, 0.15f, 0.15f));
        Material icyMat = GetOrCreateMaterial(matDir + "/IcyMat.mat", new Color(0.5f, 0.85f, 1f));
        Material startMat = GetOrCreateMaterial(matDir + "/StartMat.mat", new Color(1f, 0.9f, 0.2f));
        Material trapGateMat = GetOrCreateMaterial(matDir + "/TrapGateMat.mat", new Color(1f, 0.5f, 0f));
        Material ballMatA = GetOrCreateMaterial(matDir + "/BallMatPlayerA.mat", new Color(1f, 0.5f, 0.1f));
        Material ballMatB = GetOrCreateMaterial(matDir + "/BallMatPlayerB.mat", new Color(0.2f, 0.5f, 1f));

        // --- Table (arena root) ---
        GameObject table = new GameObject("Table");
        Rigidbody tableRb = table.AddComponent<Rigidbody>();
        tableRb.isKinematic = true;
        var tableCtrl = table.AddComponent<TableController>();
        SetPrivateField(tableCtrl, "config", config);

        // --- Floor with physical holes ---
        HoleRect[] holes = {
            new HoleRect(3.5f,  5.0f, 1.2f, 1.2f),
            new HoleRect(-3.0f, 2.0f, 1.2f, 1.2f),
            new HoleRect(1.0f, -3.5f, 1.2f, 1.2f),
            new HoleRect(-3.5f,-5.0f, 1.0f, 1.0f),
        };

        BuildFloorSegments(table.transform, holes, floorMat, holeMat, holeRimMat);

        // --- Outer Walls ---
        CreateWall("WallNorth", table.transform, new Vector3(0, 0.4f, 7.1f), new Vector3(10.4f, 0.8f, 0.4f), wallMat);
        CreateWall("WallSouth", table.transform, new Vector3(0, 0.4f, -7.1f), new Vector3(10.4f, 0.8f, 0.4f), wallMat);
        CreateWall("WallEast", table.transform, new Vector3(5.2f, 0.4f, 0f), new Vector3(0.4f, 0.8f, 14.6f), wallMat);
        CreateWall("WallWest", table.transform, new Vector3(-5.2f, 0.4f, 0f), new Vector3(0.4f, 0.8f, 14.6f), wallMat);

        // --- Internal maze walls ---
        CreateWall("MazeWall1", table.transform, new Vector3(-2f, 0.4f, 4f), new Vector3(6f, 0.8f, 0.3f), wallMat);
        CreateWall("MazeWall2", table.transform, new Vector3(2f, 0.4f, 1f), new Vector3(6f, 0.8f, 0.3f), wallMat);
        CreateWall("MazeWall3", table.transform, new Vector3(-1f, 0.4f, -2f), new Vector3(5f, 0.8f, 0.3f), wallMat);
        CreateWall("MazeWall4", table.transform, new Vector3(2.5f, 0.4f, -5f), new Vector3(5f, 0.8f, 0.3f), wallMat);

        // --- Trap Gates ---
        TrapGate trapGate1 = CreateTrapGate("TrapGate1", table.transform,
            new Vector3(3f, 0f, 2.5f), new Vector3(1.8f, 0.2f, 1.5f), trapGateMat);
        TrapGate trapGate2 = CreateTrapGate("TrapGate2", table.transform,
            new Vector3(-2.5f, 0f, -3.5f), new Vector3(1.8f, 0.2f, 1.5f), trapGateMat);

        SetPrivateField(tableCtrl, "trapGates", new TrapGate[] { trapGate1, trapGate2 });

        // --- Start zone ---
        GameObject startZone = GameObject.CreatePrimitive(PrimitiveType.Cube);
        startZone.name = "StartZone";
        startZone.transform.SetParent(table.transform);
        startZone.transform.localPosition = new Vector3(0f, 0.11f, 5.5f);
        startZone.transform.localScale = new Vector3(1.5f, 0.02f, 1.5f);
        startZone.GetComponent<Renderer>().sharedMaterial = startMat;
        startZone.GetComponent<Collider>().isTrigger = true;

        // --- Finish zone ---
        GameObject finish = GameObject.CreatePrimitive(PrimitiveType.Cube);
        finish.name = "FinishZone";
        finish.transform.SetParent(table.transform);
        finish.transform.localPosition = new Vector3(0f, 0.15f, -6f);
        finish.transform.localScale = new Vector3(2f, 0.1f, 1.5f);
        finish.GetComponent<Renderer>().sharedMaterial = finishMat;
        finish.GetComponent<Collider>().isTrigger = true;
        finish.AddComponent<FinishZone>();

        // --- Decorative 3D models at finish ---
        TryPlaceModel("Assets/Mesh/Mangkuk_Ikan.fbx", table.transform,
            new Vector3(0f, 0.2f, -6f), Vector3.one * 0.5f);
        TryPlaceModel("Assets/Mesh/Ikan.fbx", table.transform,
            new Vector3(0f, 0.4f, -6f), Vector3.one * 0.3f);

        // --- Decorative items on table edges ---
        TryPlaceModel("Assets/Mesh/Piring.fbx", table.transform,
            new Vector3(4f, 0.2f, 6f), Vector3.one * 0.4f);
        TryPlaceModel("Assets/Mesh/Cangkir.fbx", table.transform,
            new Vector3(-4f, 0.2f, 6f), Vector3.one * 0.3f);
        TryPlaceModel("Assets/Mesh/Sendok.fbx", table.transform,
            new Vector3(4.2f, 0.15f, 5.5f), Vector3.one * 0.3f);

        // --- Icy zone ---
        GameObject icyZone = GameObject.CreatePrimitive(PrimitiveType.Cube);
        icyZone.name = "IcyZone";
        icyZone.transform.SetParent(table.transform);
        icyZone.transform.localPosition = new Vector3(0f, 0.11f, -0.5f);
        icyZone.transform.localScale = new Vector3(3f, 0.02f, 2.5f);
        icyZone.GetComponent<Renderer>().sharedMaterial = icyMat;
        icyZone.GetComponent<Collider>().sharedMaterial = icyPhysMat;

        // --- Ball ---
        Vector3 ballStartPos = new Vector3(0f, 0.7f, 5.5f);
        GameObject ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        ball.name = "Ball";
        ball.tag = "Ball";
        ball.transform.position = ballStartPos;
        ball.transform.localScale = Vector3.one * 0.6f;
        ball.GetComponent<Renderer>().sharedMaterial = ballMatA;
        var ballCtrl = ball.AddComponent<BallController>();
        SetPrivateField(ballCtrl, "config", config);

        // --- InputProvider ---
        GameObject inputGO = new GameObject("InputProvider");
        var inputProv = inputGO.AddComponent<InputProvider>();

        var playerA = inputGO.AddComponent<KeyboardPlayerInput>();
        SetPrivateField(playerA, "upKey", KeyCode.W);
        SetPrivateField(playerA, "downKey", KeyCode.S);
        SetPrivateField(playerA, "leftKey", KeyCode.A);
        SetPrivateField(playerA, "rightKey", KeyCode.D);
        SetPrivateField(playerA, "skillKey", KeyCode.Q);

        var playerB = inputGO.AddComponent<KeyboardPlayerInput>();
        SetPrivateField(playerB, "upKey", KeyCode.UpArrow);
        SetPrivateField(playerB, "downKey", KeyCode.DownArrow);
        SetPrivateField(playerB, "leftKey", KeyCode.LeftArrow);
        SetPrivateField(playerB, "rightKey", KeyCode.RightArrow);
        SetPrivateField(playerB, "skillKey", KeyCode.RightShift);

        SetPrivateField(inputProv, "playerAInput", playerA);
        SetPrivateField(inputProv, "playerBInput", playerB);

        // --- ScoreManager ---
        GameObject scoreMgrGO = new GameObject("ScoreManager");
        var scoreMgr = scoreMgrGO.AddComponent<ScoreManager>();

        // --- ParticleEffects ---
        GameObject particleGO = new GameObject("ParticleEffects");
        var particleFx = particleGO.AddComponent<ParticleEffects>();

        // --- UI Canvas ---
        GameUI gameUI = BuildUI();

        // --- RoundManager ---
        GameObject roundMgrGO = new GameObject("RoundManager");
        var roundMgr = roundMgrGO.AddComponent<RoundManager>();
        SetPrivateField(roundMgr, "config", config);
        SetPrivateField(roundMgr, "ballController", ballCtrl);
        SetPrivateField(roundMgr, "tableController", tableCtrl);
        SetPrivateField(roundMgr, "inputProvider", inputProv);
        SetPrivateField(roundMgr, "scoreManager", scoreMgr);
        SetPrivateField(roundMgr, "gameUI", gameUI);
        SetPrivateField(roundMgr, "particleEffects", particleFx);
        SetPrivateField(roundMgr, "ballMatPlayerA", ballMatA);
        SetPrivateField(roundMgr, "ballMatPlayerB", ballMatB);
        roundMgr.SetBallStartPosition(ballStartPos);

        // --- FallZone ---
        GameObject fallZone = GameObject.CreatePrimitive(PrimitiveType.Cube);
        fallZone.name = "FallZone";
        fallZone.transform.position = new Vector3(0f, -5f, 0f);
        fallZone.transform.localScale = new Vector3(30f, 0.5f, 30f);
        fallZone.GetComponent<Collider>().isTrigger = true;
        fallZone.GetComponent<Renderer>().enabled = false;
        fallZone.AddComponent<FallZone>();

        // --- GameBootstrap ---
        GameObject bootstrap = new GameObject("GameBootstrap");
        var boot = bootstrap.AddComponent<GameBootstrap>();
        SetPrivateField(boot, "inputProvider", inputProv);
        SetPrivateField(boot, "tableController", tableCtrl);
        SetPrivateField(boot, "ballController", ballCtrl);
        SetPrivateField(boot, "roundManager", roundMgr);

        // --- Camera ---
        GameObject cam = new GameObject("Main Camera");
        cam.tag = "MainCamera";
        Camera camera = cam.AddComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.15f, 0.15f, 0.2f);
        cam.transform.position = new Vector3(0f, 14f, -6f);
        cam.transform.rotation = Quaternion.Euler(60f, 0f, 0f);

        // --- Light ---
        GameObject light = new GameObject("Directional Light");
        Light l = light.AddComponent<Light>();
        l.type = LightType.Directional;
        l.intensity = 1f;
        light.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

        // --- Save scene ---
        string sceneDir = "Assets/Scenes";
        if (!Directory.Exists(sceneDir))
            Directory.CreateDirectory(sceneDir);

        string scenePath = sceneDir + "/MazeRivals_Prototype.unity";
        EditorSceneManager.SaveScene(scene, scenePath);
        AssetDatabase.Refresh();

        Debug.Log("Maze Rivals prototype scene built at " + scenePath);
    }

    static void TryPlaceModel(string assetPath, Transform parent, Vector3 localPos, Vector3 scale)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
        if (prefab == null) return;

        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        instance.transform.SetParent(parent);
        instance.transform.localPosition = localPos;
        instance.transform.localScale = scale;

        // hapus collider dari model dekorasi agar tidak mengganggu gameplay
        foreach (var col in instance.GetComponentsInChildren<Collider>())
            Object.DestroyImmediate(col);
    }

    static TrapGate CreateTrapGate(string name, Transform parent, Vector3 localPos, Vector3 scale, Material mat)
    {
        GameObject gate = GameObject.CreatePrimitive(PrimitiveType.Cube);
        gate.name = name;
        gate.transform.SetParent(parent);
        gate.transform.localPosition = localPos;
        gate.transform.localScale = scale;
        gate.GetComponent<Renderer>().sharedMaterial = mat;
        return gate.AddComponent<TrapGate>();
    }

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

        // --- HUD top bar ---
        Text roundText = CreateUIText("RoundText", canvasGO.transform,
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0.5f, 1f),
            new Vector2(200, 40), new Vector2(110, -25), 22, TextAnchor.MiddleLeft);
        roundText.text = "Ronde 1/4";

        Text timerText = CreateUIText("TimerText", canvasGO.transform,
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(120, 50), new Vector2(0, -30), 36, TextAnchor.MiddleCenter);
        timerText.text = "60";

        Text scoreText = CreateUIText("ScoreText", canvasGO.transform,
            new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
            new Vector2(300, 40), new Vector2(-160, -25), 22, TextAnchor.MiddleRight);
        scoreText.text = "Pemain A: 0  |  Pemain B: 0";

        Text livesText = CreateUIText("LivesText", canvasGO.transform,
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(250, 30), new Vector2(0, -70), 20, TextAnchor.MiddleCenter);
        livesText.text = "Nyawa Miauw: 3";

        // --- Player A panel (left side) ---
        GameObject playerAPanel = CreateSidePanel("PlayerAPanel", canvasGO.transform,
            new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
            new Vector2(200, 100), new Vector2(10, 0),
            new Color(1f, 0.5f, 0.1f, 0.3f));

        Text playerAText = CreateUIText("PlayerAText", playerAPanel.transform,
            new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f),
            Vector2.zero, Vector2.zero, 16, TextAnchor.MiddleCenter);
        playerAText.text = "PEMAIN A\nTamy (MEJA)\nWASD + Q";
        var aRT = playerAText.GetComponent<RectTransform>();
        aRT.offsetMin = new Vector2(8, 5);
        aRT.offsetMax = new Vector2(-8, -5);

        // --- Player B panel (right side) ---
        GameObject playerBPanel = CreateSidePanel("PlayerBPanel", canvasGO.transform,
            new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
            new Vector2(200, 100), new Vector2(-10, 0),
            new Color(0.2f, 0.5f, 1f, 0.3f));

        Text playerBText = CreateUIText("PlayerBText", playerBPanel.transform,
            new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f),
            Vector2.zero, Vector2.zero, 16, TextAnchor.MiddleCenter);
        playerBText.text = "PEMAIN B\nMiauw (BOLA)\nPanah + RShift";
        var bRT = playerBText.GetComponent<RectTransform>();
        bRT.offsetMin = new Vector2(8, 5);
        bRT.offsetMax = new Vector2(-8, -5);

        // --- Cooldown indicators ---
        Text trapCooldownText = CreateUIText("TrapCooldownText", canvasGO.transform,
            new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f),
            new Vector2(200, 40), new Vector2(110, 30), 20, TextAnchor.MiddleLeft);
        trapCooldownText.text = "TRAP: Siap";
        trapCooldownText.color = Color.green;

        Text boostCooldownText = CreateUIText("BoostCooldownText", canvasGO.transform,
            new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f),
            new Vector2(200, 40), new Vector2(-110, 30), 20, TextAnchor.MiddleRight);
        boostCooldownText.text = "BOOST: Siap";
        boostCooldownText.color = Color.green;

        // --- Swap screen panel ---
        GameObject swapPanel = CreatePanel("SwapPanel", canvasGO.transform,
            new Color(0f, 0f, 0f, 0.85f));
        Text swapText = CreateUIText("SwapText", swapPanel.transform,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(700, 300), Vector2.zero, 32, TextAnchor.MiddleCenter);
        swapText.text = "";

        // --- Match end panel ---
        GameObject matchEndPanel = CreatePanel("MatchEndPanel", canvasGO.transform,
            new Color(0f, 0f, 0.1f, 0.9f));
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
        SetPrivateField(gameUI, "roundText", roundText);
        SetPrivateField(gameUI, "timerText", timerText);
        SetPrivateField(gameUI, "scoreText", scoreText);
        SetPrivateField(gameUI, "livesText", livesText);
        SetPrivateField(gameUI, "playerAPanel", playerAPanel);
        SetPrivateField(gameUI, "playerAText", playerAText);
        SetPrivateField(gameUI, "playerBPanel", playerBPanel);
        SetPrivateField(gameUI, "playerBText", playerBText);
        SetPrivateField(gameUI, "swapPanel", swapPanel);
        SetPrivateField(gameUI, "swapText", swapText);
        SetPrivateField(gameUI, "matchEndPanel", matchEndPanel);
        SetPrivateField(gameUI, "matchEndText", matchEndText);
        SetPrivateField(gameUI, "trapCooldownText", trapCooldownText);
        SetPrivateField(gameUI, "boostCooldownText", boostCooldownText);

        return gameUI;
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

    static GameObject CreatePanel(string name, Transform parent, Color color)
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

    static void BuildFloorSegments(Transform parent, HoleRect[] holes, Material floorMat, Material holeMat, Material rimMat)
    {
        float arenaXMin = -5f, arenaXMax = 5f;
        float arenaZMin = -7f, arenaZMax = 7f;

        List<float> zCuts = new List<float> { arenaZMin, arenaZMax };
        foreach (var h in holes)
        {
            zCuts.Add(h.zMin);
            zCuts.Add(h.zMax);
        }
        zCuts.Sort();

        int tileIndex = 0;
        for (int i = 0; i < zCuts.Count - 1; i++)
        {
            float zMin = zCuts[i];
            float zMax = zCuts[i + 1];
            if (zMax - zMin < 0.01f) continue;

            List<HoleRect> stripHoles = new List<HoleRect>();
            foreach (var h in holes)
            {
                if (h.zMin <= zMin + 0.01f && h.zMax >= zMax - 0.01f)
                    stripHoles.Add(h);
            }

            if (stripHoles.Count == 0)
            {
                CreateFloorTile("Floor_" + tileIndex++, parent,
                    arenaXMin, arenaXMax, zMin, zMax, floorMat);
            }
            else
            {
                stripHoles.Sort((a, b) => a.xMin.CompareTo(b.xMin));

                float xCursor = arenaXMin;
                foreach (var h in stripHoles)
                {
                    if (h.xMin - xCursor > 0.01f)
                    {
                        CreateFloorTile("Floor_" + tileIndex++, parent,
                            xCursor, h.xMin, zMin, zMax, floorMat);
                    }

                    CreateHoleVisual("Hole_" + tileIndex, parent,
                        (h.xMin + h.xMax) / 2f, (zMin + zMax) / 2f,
                        h.xMax - h.xMin, zMax - zMin, holeMat, rimMat);

                    xCursor = h.xMax;
                }

                if (arenaXMax - xCursor > 0.01f)
                {
                    CreateFloorTile("Floor_" + tileIndex++, parent,
                        xCursor, arenaXMax, zMin, zMax, floorMat);
                }
            }
        }
    }

    static void CreateFloorTile(string name, Transform parent,
        float xMin, float xMax, float zMin, float zMax, Material mat)
    {
        GameObject tile = GameObject.CreatePrimitive(PrimitiveType.Cube);
        tile.name = name;
        tile.transform.SetParent(parent);
        tile.transform.localPosition = new Vector3(
            (xMin + xMax) / 2f, 0f, (zMin + zMax) / 2f);
        tile.transform.localScale = new Vector3(
            xMax - xMin, 0.2f, zMax - zMin);
        tile.GetComponent<Renderer>().sharedMaterial = mat;
    }

    static void CreateHoleVisual(string name, Transform parent,
        float cx, float cz, float w, float d, Material holeMat, Material rimMat)
    {
        GameObject holeGroup = new GameObject(name);
        holeGroup.transform.SetParent(parent);
        holeGroup.transform.localPosition = new Vector3(cx, 0f, cz);

        GameObject bg = GameObject.CreatePrimitive(PrimitiveType.Cube);
        bg.name = "HoleBackground";
        bg.transform.SetParent(holeGroup.transform);
        bg.transform.localPosition = new Vector3(0f, -0.2f, 0f);
        bg.transform.localScale = new Vector3(w, 0.01f, d);
        bg.GetComponent<Renderer>().sharedMaterial = holeMat;
        Object.DestroyImmediate(bg.GetComponent<Collider>());

        float rimThickness = 0.08f;
        float rimHeight = 0.15f;

        CreateRimPiece(name + "_RimN", holeGroup.transform, rimMat,
            new Vector3(0f, 0f, d / 2f - rimThickness / 2f),
            new Vector3(w, rimHeight, rimThickness));
        CreateRimPiece(name + "_RimS", holeGroup.transform, rimMat,
            new Vector3(0f, 0f, -d / 2f + rimThickness / 2f),
            new Vector3(w, rimHeight, rimThickness));
        CreateRimPiece(name + "_RimE", holeGroup.transform, rimMat,
            new Vector3(w / 2f - rimThickness / 2f, 0f, 0f),
            new Vector3(rimThickness, rimHeight, d));
        CreateRimPiece(name + "_RimW", holeGroup.transform, rimMat,
            new Vector3(-w / 2f + rimThickness / 2f, 0f, 0f),
            new Vector3(rimThickness, rimHeight, d));
    }

    static void CreateRimPiece(string name, Transform parent, Material mat,
        Vector3 localPos, Vector3 scale)
    {
        GameObject rim = GameObject.CreatePrimitive(PrimitiveType.Cube);
        rim.name = name;
        rim.transform.SetParent(parent);
        rim.transform.localPosition = localPos;
        rim.transform.localScale = scale;
        rim.GetComponent<Renderer>().sharedMaterial = mat;
        Object.DestroyImmediate(rim.GetComponent<Collider>());
    }

    static GameObject CreateWall(string name, Transform parent, Vector3 localPos, Vector3 scale, Material mat)
    {
        GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
        wall.name = name;
        wall.transform.SetParent(parent);
        wall.transform.localPosition = localPos;
        wall.transform.localScale = scale;
        wall.GetComponent<Renderer>().sharedMaterial = mat;
        return wall;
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

    static void SetPrivateField(object obj, string fieldName, object value)
    {
        var field = obj.GetType().GetField(fieldName,
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        if (field != null) field.SetValue(obj, value);
    }

    static void EnsureTagExists(string tag)
    {
        var asset = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
        if (asset == null || asset.Length == 0) return;

        SerializedObject tagManager = new SerializedObject(asset[0]);
        SerializedProperty tags = tagManager.FindProperty("tags");

        for (int i = 0; i < tags.arraySize; i++)
        {
            if (tags.GetArrayElementAtIndex(i).stringValue == tag)
                return;
        }

        tags.InsertArrayElementAtIndex(tags.arraySize);
        tags.GetArrayElementAtIndex(tags.arraySize - 1).stringValue = tag;
        tagManager.ApplyModifiedProperties();
    }
}
