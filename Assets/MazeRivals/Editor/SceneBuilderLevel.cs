using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;

public class SceneBuilderLevel
{
    const string MeshDir = "Assets/Mesh/";
    const string MatDir = "Assets/MazeRivals/Materials";
    const string PhysMatDir = "Assets/MazeRivals/PhysicMaterials";

    public static void BuildMejaDapur()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        EnsureDir(MatDir);
        EnsureDir(PhysMatDir);

        // --- BootstrapChecker (auto-redirect saat play langsung) ---
        GameObject checker = new GameObject("BootstrapChecker");
        var bc = checker.AddComponent<BootstrapChecker>();
        SetSceneReferenceField(bc, "bootstrapperScene", "Assets/Scenes/Bootstrapper.unity");

        // --- Physic Materials ---
        PhysicMaterial pmTaplak = GetOrCreatePhysMat(PhysMatDir + "/PM_Taplak.physicMaterial",
            0.5f, 0.5f, 0f, PhysicMaterialCombine.Average, PhysicMaterialCombine.Minimum);
        PhysicMaterial pmPagar = GetOrCreatePhysMat(PhysMatDir + "/PM_Pagar.physicMaterial",
            0.1f, 0.1f, 0.5f, PhysicMaterialCombine.Minimum, PhysicMaterialCombine.Maximum);

        // --- Visual Materials ---
        Material lantaiMat = GetOrCreateMaterial(MatDir + "/LantaiMat.mat", new Color(0.76f, 0.7f, 0.6f));

        // ==========================================================
        // LINGKUNGAN (per level)
        // ==========================================================

        GameObject lingkungan = new GameObject("Lingkungan");

        // Lantai
        GameObject lantai = GameObject.CreatePrimitive(PrimitiveType.Plane);
        lantai.name = "Lantai";
        lantai.transform.SetParent(lingkungan.transform);
        lantai.transform.localPosition = Vector3.zero;
        lantai.transform.localScale = new Vector3(8, 1, 6);
        lantai.GetComponent<Renderer>().sharedMaterial = lantaiMat;

        // Camera
        GameObject cam = new GameObject("Main Camera");
        cam.tag = "MainCamera";
        cam.transform.SetParent(lingkungan.transform);
        Camera camera = cam.AddComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.15f, 0.15f, 0.2f);
        camera.fieldOfView = 45f;
        cam.transform.localPosition = new Vector3(0, 30, 18);
        cam.transform.localRotation = Quaternion.Euler(53, 180, 0);
        cam.AddComponent<AudioListener>();

        // Directional Light
        GameObject light = new GameObject("Directional Light");
        light.transform.SetParent(lingkungan.transform);
        Light l = light.AddComponent<Light>();
        l.type = LightType.Directional;
        l.intensity = 1.1f;
        l.shadows = LightShadows.Soft;
        light.transform.position = new Vector3(0, 20, 0);
        light.transform.rotation = Quaternion.Euler(50, -30, 0);


        // ==========================================================
        // MEJA_KAKI (terpisah, tidak ikut miring)
        // ==========================================================

        GameObject mejaKaki = new GameObject("Meja_Kaki");
        mejaKaki.transform.position = new Vector3(0, 6, 0);

        // ==========================================================
        // MEJA PIVOT
        // ==========================================================

        GameObject mejaPivot = new GameObject("MejaPivot");
        mejaPivot.transform.position = new Vector3(0, 6, 0);
        Rigidbody pivotRb = mejaPivot.AddComponent<Rigidbody>();
        pivotRb.isKinematic = true;
        pivotRb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;

        // GameConfig
        string configPath = "Assets/MazeRivals/Config/GameConfig.asset";
        GameConfig config = AssetDatabase.LoadAssetAtPath<GameConfig>(configPath);
        var tableCtrl = mejaPivot.AddComponent<TableController>();
        if (config != null) SetField(tableCtrl, "config", config);

        // --- Meja_Kayu ---
        GameObject mejaKayuPrefab = LoadFBX("Meja_Kayu.fbx");
        if (mejaKayuPrefab != null)
        {
            GameObject mejaKayu = InstantiateFBX(mejaKayuPrefab, mejaPivot.transform, Vector3.zero, Quaternion.identity, Vector3.one);
            mejaKayu.name = "Meja_Kayu";

            Transform kakiChild = mejaKayu.transform.Find("Meja_Kaki");
            if (kakiChild != null)
                kakiChild.SetParent(mejaKaki.transform, false);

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

            GameObject ikanPrefab = LoadFBX("Ikan.fbx");
            if (ikanPrefab != null)
            {
                Transform ikanBawaan = FindDeep(mangkuk.transform, "Ikan");
                if (ikanBawaan != null) ikanBawaan.gameObject.SetActive(false);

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

        // --- Trigger Lubang ---
        CreateHoleTrigger("Trigger_Lubang_1", mejaPivot.transform, new Vector3(1.85f, -0.6f, -2.54f), 0.8f);
        CreateHoleTrigger("Trigger_Lubang_2", mejaPivot.transform, new Vector3(1.85f, -0.6f, 2.54f), 0.8f);
        CreateHoleTrigger("Trigger_Lubang_3", mejaPivot.transform, new Vector3(-5.31f, -0.6f, 0), 0.9f);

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
        // DEKORASI
        // ==========================================================

        GameObject dekorasi = new GameObject("Dekorasi");
        TryPlaceDecor("Piring.fbx", dekorasi.transform, new Vector3(17, 0, 3.5f), Quaternion.Euler(0, 20, 0), Vector3.one);
        TryPlaceDecor("Cangkir.fbx", dekorasi.transform, new Vector3(18.5f, 0, 8), Quaternion.Euler(0, -20, 0), Vector3.one);
        TryPlaceDecor("Sendok.fbx", dekorasi.transform, new Vector3(15.5f, 0, 9), Quaternion.Euler(0, 35, 0), Vector3.one);

        // ==========================================================
        // SAVE
        // ==========================================================

        string sceneDir = "Assets/Scenes";
        EnsureDir(sceneDir);
        string scenePath = sceneDir + "/Level_MejaDapur.unity";
        EditorSceneManager.SaveScene(scene, scenePath);
        AssetDatabase.Refresh();

        Debug.Log("Level Meja Dapur scene built at " + scenePath);
    }

    // ================================================================
    // NEW LEVEL SCAFFOLD
    // ================================================================

    [MenuItem("Tools/Maze Rivals/New Level Scene", priority = 20)]
    static void NewLevelSceneDialog()
    {
        string name = EditorInputDialog.Show("New Level Scene", "Nama level (contoh: Ruang_Tamu):", "Level_Baru");
        if (string.IsNullOrEmpty(name)) return;

        string safeName = name.Replace(" ", "_");
        string scenePath = "Assets/Scenes/" + safeName + ".unity";

        if (File.Exists(scenePath))
        {
            EditorUtility.DisplayDialog("Error", "Scene sudah ada: " + scenePath, "OK");
            return;
        }

        ScaffoldLevelScene(scenePath, name);
    }

    public static void ScaffoldLevelScene(string scenePath, string levelName)
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // BootstrapChecker
        GameObject checker = new GameObject("BootstrapChecker");
        var bc = checker.AddComponent<BootstrapChecker>();
        SetSceneReferenceField(bc, "bootstrapperScene", "Assets/Scenes/Bootstrapper.unity");

        // Camera
        GameObject cam = new GameObject("Main Camera");
        cam.tag = "MainCamera";
        Camera camera = cam.AddComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.15f, 0.15f, 0.2f);
        camera.fieldOfView = 45f;
        cam.transform.position = new Vector3(0, 30, 18);
        cam.transform.rotation = Quaternion.Euler(53, 180, 0);
        cam.AddComponent<AudioListener>();

        // Directional Light
        GameObject light = new GameObject("Directional Light");
        Light l = light.AddComponent<Light>();
        l.type = LightType.Directional;
        l.intensity = 1.1f;
        l.shadows = LightShadows.Soft;
        light.transform.position = new Vector3(0, 20, 0);
        light.transform.rotation = Quaternion.Euler(50, -30, 0);

        // MejaPivot (wajib ada)
        GameObject mejaPivot = new GameObject("MejaPivot");
        mejaPivot.transform.position = new Vector3(0, 6, 0);
        Rigidbody pivotRb = mejaPivot.AddComponent<Rigidbody>();
        pivotRb.isKinematic = true;
        pivotRb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;

        string configPath = "Assets/MazeRivals/Config/GameConfig.asset";
        GameConfig config = AssetDatabase.LoadAssetAtPath<GameConfig>(configPath);
        var tableCtrl = mejaPivot.AddComponent<TableController>();
        if (config != null) SetField(tableCtrl, "config", config);

        // Placeholder table surface
        GameObject surface = GameObject.CreatePrimitive(PrimitiveType.Cube);
        surface.name = "TableSurface_Placeholder";
        surface.transform.SetParent(mejaPivot.transform);
        surface.transform.localPosition = Vector3.zero;
        surface.transform.localScale = new Vector3(24, 0.2f, 12);

        // Zona Finish (wajib ada)
        GameObject zonaFinish = new GameObject("Zona_Finish");
        zonaFinish.transform.SetParent(mejaPivot.transform);
        zonaFinish.transform.localPosition = new Vector3(-11, 0.5f, 0);
        BoxCollider finishCol = zonaFinish.AddComponent<BoxCollider>();
        finishCol.isTrigger = true;
        finishCol.size = new Vector3(2f, 1f, 10f);
        zonaFinish.AddComponent<FinishZone>();

        // Zona Jatuh (wajib ada)
        GameObject zonaJatuh = new GameObject("Zona_Jatuh");
        zonaJatuh.transform.position = new Vector3(0, 3, 0);
        BoxCollider jatuhCol = zonaJatuh.AddComponent<BoxCollider>();
        jatuhCol.isTrigger = true;
        jatuhCol.size = new Vector3(80, 1, 60);
        zonaJatuh.AddComponent<FallZone>();

        // Save
        EnsureDir(Path.GetDirectoryName(scenePath));
        EditorSceneManager.SaveScene(scene, scenePath);
        AssetDatabase.Refresh();

        // Auto-add to Build Settings
        SceneBuilderBootstrapper.SyncBuildSettings();

        // LevelData + daftarkan ke LevelRegistry
        string dataPath = "Assets/MazeRivals/Config/" + Path.GetFileNameWithoutExtension(scenePath) + ".asset";
        LevelData data = AssetDatabase.LoadAssetAtPath<LevelData>(dataPath);
        if (data == null)
        {
            data = ScriptableObject.CreateInstance<LevelData>();
            data.levelName = levelName;
            if (config != null)
            {
                data.maxPitch = config.maxTiltAngle;
                data.maxRoll = config.maxTiltAngle;
            }
            AssetDatabase.CreateAsset(data, dataPath);
        }
        SetSceneReferenceField(data, "scene", scenePath);
        EditorUtility.SetDirty(data);

        var registry = SceneBuilderBootstrapper.GetOrCreateRegistry("Assets/MazeRivals/Config/LevelRegistry.asset");
        SceneBuilderBootstrapper.RegisterLevel(registry, data);

        Debug.Log("Level scaffold created at " + scenePath + " — edit manually from here.");
    }

    // ================================================================
    // LIGHTING
    // ================================================================

    const string LightingSettingsPath = "Assets/MazeRivals/Config/LevelLightingSettings.lighting";

    // Scene yang di-load lewat script tidak mendapat ambient/reflection probe hasil Auto Generate,
    // jadi probe harus di-generate dan disimpan sebagai LightingData.asset.
    static void GenerateEnvironmentLighting(UnityEngine.SceneManagement.Scene scene)
    {
        var settings = AssetDatabase.LoadAssetAtPath<LightingSettings>(LightingSettingsPath);
        if (settings == null)
        {
            settings = new LightingSettings { name = "LevelLightingSettings" };
            settings.bakedGI = false;
            settings.realtimeGI = false;
            AssetDatabase.CreateAsset(settings, LightingSettingsPath);
        }

        Lightmapping.lightingSettings = settings;
#pragma warning disable 618
        Lightmapping.giWorkflowMode = Lightmapping.GIWorkflowMode.OnDemand;
#pragma warning restore 618

        if (!Lightmapping.Bake())
            Debug.LogWarning("Generate Lighting gagal untuk " + scene.path);

        EditorSceneManager.SaveScene(scene);
    }

    [MenuItem("Tools/Maze Rivals/Generate Lighting (Open Scene)", priority = 21)]
    static void GenerateLightingForOpenScene()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (string.IsNullOrEmpty(scene.path))
        {
            EditorUtility.DisplayDialog("Error", "Simpan scene dulu sebelum Generate Lighting.", "OK");
            return;
        }
        EditorSceneManager.SaveScene(scene);
        GenerateEnvironmentLighting(scene);
        Debug.Log("Lighting generated untuk " + scene.path);
    }

    // ================================================================
    // HELPERS
    // ================================================================

    static void SetSceneReferenceField(object obj, string fieldName, string scenePath)
    {
        string guid = AssetDatabase.AssetPathToGUID(scenePath);
        if (string.IsNullOrEmpty(guid)) return;

        var field = obj.GetType().GetField(fieldName,
            System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        if (field == null) return;

        var sceneRef = field.GetValue(obj);
        if (sceneRef == null)
        {
            sceneRef = new Eflatun.SceneReference.SceneReference();
            field.SetValue(obj, sceneRef);
        }

        var guidField = typeof(Eflatun.SceneReference.SceneReference).GetField("guid",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        if (guidField != null)
            guidField.SetValue(sceneRef, guid);

        field.SetValue(obj, sceneRef);
    }

    static GameObject LoadFBX(string fileName)
    {
        return AssetDatabase.LoadAssetAtPath<GameObject>(MeshDir + fileName);
    }

    static GameObject InstantiateFBX(GameObject prefab, Transform parent, Vector3 localPos, Quaternion localRot, Vector3 scale)
    {
        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        if (parent != null) instance.transform.SetParent(parent, false);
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
}
