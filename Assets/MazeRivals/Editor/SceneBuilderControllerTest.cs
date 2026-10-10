using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;

public class SceneBuilderControllerTest
{
    const string MeshDir = "Assets/Mesh/";
    const string MatDir = "Assets/MazeRivals/Materials";
    const string ConfigDir = "Assets/MazeRivals/Config";
    const string PhysMatDir = "Assets/MazeRivals/PhysicMaterials";

    [MenuItem("Tools/Maze Rivals/Build Controller Test Scene")]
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
            AssetDatabase.CreateAsset(config, configPath);
            AssetDatabase.SaveAssets();
        }

        // --- Physic Materials ---
        PhysicMaterial pmBola = GetOrCreatePhysMat(PhysMatDir + "/PM_Bola.physicMaterial",
            0.4f, 0.4f, 0f, PhysicMaterialCombine.Average, PhysicMaterialCombine.Minimum);
        PhysicMaterial pmDinding = GetOrCreatePhysMat(PhysMatDir + "/PM_Pagar.physicMaterial",
            0.1f, 0.1f, 0.5f, PhysicMaterialCombine.Minimum, PhysicMaterialCombine.Maximum);

        // ==========================================================
        // LINGKUNGAN
        // ==========================================================

        // Directional Light
        GameObject light = new GameObject("Directional Light");
        Light l = light.AddComponent<Light>();
        l.type = LightType.Directional;
        l.intensity = 1.1f;
        l.shadows = LightShadows.Soft;
        light.transform.position = new Vector3(0, 20, 0);
        light.transform.rotation = Quaternion.Euler(50, -30, 0);

        // Main Camera (top-down, sedikit miring)
        GameObject cam = new GameObject("Main Camera");
        cam.tag = "MainCamera";
        Camera camera = cam.AddComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.12f, 0.12f, 0.18f);
        camera.fieldOfView = 45f;
        cam.transform.position = new Vector3(0, 25, 12);
        cam.transform.rotation = Quaternion.Euler(55, 180, 0);

        // Lantai
        GameObject lantai = GameObject.CreatePrimitive(PrimitiveType.Plane);
        lantai.name = "Lantai";
        lantai.transform.localScale = new Vector3(5, 1, 5);
        var lantaiMat = GetOrCreateMaterial(MatDir + "/LantaiMat.mat", new Color(0.3f, 0.3f, 0.35f));
        lantai.GetComponent<Renderer>().sharedMaterial = lantaiMat;

        // ==========================================================
        // MEJA PIVOT (bidang miring)
        // ==========================================================

        GameObject mejaPivot = new GameObject("MejaPivot");
        mejaPivot.transform.position = new Vector3(0, 6, 0);
        Rigidbody pivotRb = mejaPivot.AddComponent<Rigidbody>();
        pivotRb.isKinematic = true;
        pivotRb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
        var tableCtrl = mejaPivot.AddComponent<TableController>();
        SetField(tableCtrl, "config", config);

        // Permukaan meja sederhana
        GameObject permukaan = GameObject.CreatePrimitive(PrimitiveType.Cube);
        permukaan.name = "Permukaan";
        permukaan.transform.SetParent(mejaPivot.transform);
        permukaan.transform.localPosition = new Vector3(0, -0.3f, 0);
        permukaan.transform.localScale = new Vector3(16, 1f, 10);
        var mejaMat = GetOrCreateMaterial(MatDir + "/TestMejaMat.mat", new Color(0.55f, 0.4f, 0.25f));
        permukaan.GetComponent<Renderer>().sharedMaterial = mejaMat;

        var surface = mejaPivot.AddComponent<TableSurface>();
        surface.surfaceHeight = 0.2f;
        surface.center = Vector2.zero;
        surface.size = new Vector2(16f, 10f);

        // Dinding pembatas (4 sisi)
        float wallH = 0.8f;
        float wallY = 0.2f + wallH / 2f;
        var dindingMat = GetOrCreateMaterial(MatDir + "/TestDindingMat.mat", new Color(0.35f, 0.28f, 0.18f));

        CreateWall("Dinding_Depan", mejaPivot.transform, new Vector3(0, wallY, 5.1f), new Vector3(16, wallH, 0.2f), dindingMat, pmDinding);
        CreateWall("Dinding_Belakang", mejaPivot.transform, new Vector3(0, wallY, -5.1f), new Vector3(16, wallH, 0.2f), dindingMat, pmDinding);
        CreateWall("Dinding_Kiri", mejaPivot.transform, new Vector3(-8.1f, wallY, 0), new Vector3(0.2f, wallH, 10.4f), dindingMat, pmDinding);
        CreateWall("Dinding_Kanan", mejaPivot.transform, new Vector3(8.1f, wallY, 0), new Vector3(0.2f, wallH, 10.4f), dindingMat, pmDinding);

        // ==========================================================
        // BOLA
        // ==========================================================

        GameObject bola = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        bola.name = "Bola_Test";
        bola.transform.position = new Vector3(0, 6.7f, 0);
        bola.tag = "Ball";

        SphereCollider ballSC = bola.GetComponent<SphereCollider>();
        ballSC.sharedMaterial = pmBola;

        var ballMat = GetOrCreateMaterial(MatDir + "/BallMatPlayerA.mat", new Color(1f, 0.5f, 0.1f));
        bola.GetComponent<Renderer>().sharedMaterial = ballMat;

        Rigidbody ballRb = bola.AddComponent<Rigidbody>();
        ballRb.mass = 1f;
        ballRb.drag = 0.3f;
        ballRb.angularDrag = 0.5f;
        ballRb.interpolation = RigidbodyInterpolation.Interpolate;
        ballRb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

        var ballCtrl = bola.AddComponent<BallController>();
        SetField(ballCtrl, "config", config);

        // ==========================================================
        // ZONA JATUH (catch-all)
        // ==========================================================

        GameObject zonaJatuh = new GameObject("Zona_Jatuh");
        zonaJatuh.transform.position = new Vector3(0, 2, 0);
        BoxCollider jatuhCol = zonaJatuh.AddComponent<BoxCollider>();
        jatuhCol.isTrigger = true;
        jatuhCol.size = new Vector3(60, 1, 60);
        zonaJatuh.AddComponent<FallZone>();

        // ==========================================================
        // SERIAL CONTROLLER (Ardity)
        // ==========================================================

        GameObject serialGO = new GameObject("SerialControllerManager");

        GameObject serial1GO = new GameObject("SerialPlayer1");
        serial1GO.transform.SetParent(serialGO.transform);
        var sc1 = serial1GO.AddComponent<SerialController>();
        sc1.portName = "COM3";
        sc1.baudRate = 115200;
        sc1.reconnectionDelay = 1000;
        sc1.maxUnreadMessages = 1;
        serial1GO.SetActive(false);

        var serialMgr = serialGO.AddComponent<SerialControllerManager>();
        SetField(serialMgr, "serialPlayer1", sc1);

        // ==========================================================
        // ARDUINO INPUT + TEST INPUT
        // ==========================================================

        GameObject inputGO = new GameObject("TestInput");

        var arduinoInput = inputGO.AddComponent<ArduinoPlayerInput>();
        arduinoInput.SetSerialManager(serialMgr);
        arduinoInput.SetConfig(config);
        arduinoInput.SetPlayerId(1);

        // --- Control Profiles (4 kombinasi) ---
        ControlProfile profileGyroTable = GetOrCreateProfile(ConfigDir + "/Profile_GyroTable.asset", 1f, 0f, 0.7f);
        ControlProfile profileGyroBall = GetOrCreateProfile(ConfigDir + "/Profile_GyroBall.asset", 1f, 0.05f, 0.5f);
        ControlProfile profileAnalogTable = GetOrCreateProfile(ConfigDir + "/Profile_AnalogTable.asset", 1f, 0f, 0.3f);
        ControlProfile profileAnalogBall = GetOrCreateProfile(ConfigDir + "/Profile_AnalogBall.asset", 1f, 0.05f, 0f);

        var testInput = inputGO.AddComponent<TestControllerInput>();
        SetField(testInput, "arduino", arduinoInput);
        SetField(testInput, "tableController", tableCtrl);
        SetField(testInput, "ballController", ballCtrl);
        SetField(testInput, "profileGyroTable", profileGyroTable);
        SetField(testInput, "profileGyroball", profileGyroBall);
        SetField(testInput, "profileAnalogTable", profileAnalogTable);
        SetField(testInput, "profileAnalogBall", profileAnalogBall);

        // ==========================================================
        // UI
        // ==========================================================

        var testUI = inputGO.AddComponent<ControllerTestUI>();
        SetField(testUI, "testInput", testInput);
        SetField(testUI, "arduinoInput", arduinoInput);
        SetField(testUI, "serialManager", serialMgr);
        SetField(testUI, "tableController", tableCtrl);
        SetField(testUI, "ballController", ballCtrl);

        // ==========================================================
        // RESPAWN (sederhana: reset posisi bola saat jatuh)
        // ==========================================================

        var respawner = bola.AddComponent<TestBallRespawn>();
        SetField(respawner, "ballController", ballCtrl);
        SetField(respawner, "surface", surface);
        SetField(respawner, "config", config);
        SetField(respawner, "startPlane", Vector2.zero);

        // ==========================================================
        // SAVE
        // ==========================================================

        string sceneDir = "Assets/Scenes";
        EnsureDir(sceneDir);
        string scenePath = sceneDir + "/ControllerTest.unity";
        EditorSceneManager.SaveScene(scene, scenePath);
        AssetDatabase.Refresh();

        Debug.Log("Controller Test scene built at " + scenePath);
    }

    static void CreateWall(string name, Transform parent, Vector3 localPos, Vector3 scale,
        Material mat, PhysicMaterial physMat)
    {
        GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
        wall.name = name;
        wall.transform.SetParent(parent);
        wall.transform.localPosition = localPos;
        wall.transform.localScale = scale;
        wall.GetComponent<Renderer>().sharedMaterial = mat;
        wall.GetComponent<BoxCollider>().sharedMaterial = physMat;
        wall.AddComponent<TableWall>();
    }

    // ================================================================
    // HELPERS (same as SceneBuilderWithAsset)
    // ================================================================

    static ControlProfile GetOrCreateProfile(string path, float sensitivity, float deadzone, float smoothing)
    {
        ControlProfile profile = AssetDatabase.LoadAssetAtPath<ControlProfile>(path);
        if (profile == null)
        {
            profile = ScriptableObject.CreateInstance<ControlProfile>();
            profile.sensitivity = sensitivity;
            profile.deadzone = deadzone;
            profile.smoothing = smoothing;
            AssetDatabase.CreateAsset(profile, path);
            AssetDatabase.SaveAssets();
        }
        return profile;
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
}
