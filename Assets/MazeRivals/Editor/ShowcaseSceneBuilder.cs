using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Membuat scene uji "Showcase_Kucing": kotak dummy sebagai papan level, kucing hidup, konter dan props dapur.
// Tidak butuh Bootstrapper atau MatchState. Aman dijalankan ulang (scene ditimpa).
public static class ShowcaseSceneBuilder
{
    const string ScenePath = "Assets/Scenes/Showcase_Kucing.unity";
    const string KonterDir = "Assets/Mesh/KonterDapur/";
    static readonly Color CounterTint = new Color(0.62f, 0.7f, 0.82f);   // counter abu-biru (sejuk), beda hue dari dinding hangat
    static readonly Color WellTint = new Color(0.34f, 0.4f, 0.52f);
    static readonly Color WallCream = new Color(0.93f, 0.86f, 0.72f);
    const string MatDir = "Assets/Mesh/Kucing/Materials/";

    [MenuItem("Tools/Maze Rivals/Buat Scene Showcase Kucing", priority = 31)]
    static void Build()
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Mesh/Kucing/kcg_kucing.fbx") == null)
        {
            EditorUtility.DisplayDialog("Showcase Kucing", "kcg_kucing.fbx tidak ditemukan di Assets/Mesh/Kucing. Pastikan file sudah ada.", "OK");
            return;
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        if (!AssetDatabase.IsValidFolder("Assets/Mesh/Kucing/Materials")) AssetDatabase.CreateFolder("Assets/Mesh/Kucing", "Materials");
        if (!AssetDatabase.IsValidFolder("Assets/Scenes")) AssetDatabase.CreateFolder("Assets", "Scenes");

        // kamera dan cahaya sama seperti level
        var camGO = new GameObject("Main Camera") { tag = "MainCamera" };
        var cam = camGO.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.15f, 0.15f, 0.2f);
        cam.fieldOfView = 45f;
        camGO.transform.position = new Vector3(0, 30, 18);
        camGO.transform.rotation = Quaternion.Euler(53, 180, 0);
        camGO.AddComponent<AudioListener>();

        var lightGO = new GameObject("Directional Light");
        var l = lightGO.AddComponent<Light>();
        l.type = LightType.Directional;
        l.intensity = 1.1f;
        l.shadows = LightShadows.Soft;
        lightGO.transform.rotation = Quaternion.Euler(50, -30, 0);

        // ---- papan dummy ----
        var pivot = new GameObject("MejaPivot").transform;
        pivot.position = new Vector3(0, 6, 0);

        Transform board = Box("Papan_Dummy", pivot, new Vector3(0, -0.15f, 0), new Vector3(25.2f, 0.3f, 17.2f), new Color(0.78f, 0.6f, 0.38f));
        Box("Dummy_Garis_Tengah", pivot, new Vector3(0, 0.01f, 0), new Vector3(0.15f, 0.02f, 17.2f), new Color(0.5f, 0.36f, 0.2f));
        Box("Dummy_Start", pivot, new Vector3(0, 0.02f, 6.5f), new Vector3(3f, 0.04f, 3f), new Color(0.35f, 0.65f, 0.95f));
        Box("Dummy_Finish", pivot, new Vector3(0, 0.02f, -6.5f), new Vector3(3f, 0.04f, 3f), new Color(0.35f, 0.85f, 0.4f));
        foreach (Vector2 h in new[] { new Vector2(-6, 1), new Vector2(5, -1.5f), new Vector2(-2, -3.5f) })
            Box("Dummy_Lubang", pivot, new Vector3(h.x, 0.02f, h.y), new Vector3(2.2f, 0.04f, 2.2f), new Color(0.08f, 0.06f, 0.06f));

        // bola dummy
        var ballGO = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        ballGO.name = "Bola_Dummy";
        Object.DestroyImmediate(ballGO.GetComponent<Collider>());
        ballGO.transform.SetParent(pivot, false);
        ballGO.transform.localScale = Vector3.one;
        ballGO.GetComponent<Renderer>().sharedMaterial = ColorMat("Showcase_Bola", new Color(1f, 0.55f, 0.2f));

        BuildKitchenEnv(pivot, "Lingkungan");

        // ---- kucing ----
        TableCatPresenter cat = CatStageBuilder.InstallCat(pivot, false);
        if (cat == null) return;
        cat.lookTargetOverride = ballGO.transform;

        TableCatPresenter ballCat = CatStageBuilder.InstallCat(pivot, false, true);
        if (ballCat != null) ballCat.lookTargetOverride = ballGO.transform;

        var driver = new GameObject("ShowcaseDriver").AddComponent<ShowcaseDriver>();
        driver.pivot = pivot;
        driver.ball = ballGO.transform;
        driver.cat = cat;
        driver.ballCat = ballCat;

        AssetDatabase.SaveAssets();
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), ScenePath);
        Selection.activeGameObject = cat.gameObject;
        Debug.Log("Scene showcase dibuat: " + ScenePath + ". Tekan Play. Tombol: 1-6 pose, Q/E/W miring papan, C ganti kucing, S ganti sisi, B bola.");
    }

    // Konter, backsplash, dan props dapur di sekitar papan. Dipakai scene showcase dan integrasi level.
    public static Transform BuildKitchenEnv(Transform pivot, string rootName)
    {
        // ---- konter, backsplash, props ----
        float y = pivot.position.y - 0.3f;   // permukaan konter
        var env = new GameObject(rootName).transform;


        for (int x = -24; x <= 24; x += 4)
        {
            var bs = Place(KonterDir + "Batch2_Lingkungan/ktr_env_backsplash.fbx", env, new Vector3(x, y, -10.5f), 0f, 1f);
            if (bs != null) bs.transform.localScale = new Vector3(1f, 0.75f, 1f);   // backsplash setengah tinggi (2), sisanya dinding krem
        }
        // dinding krem di atas backsplash (latar belakang: hangat, pudar)
        Transform wall = Box("Dinding_Krem", env, new Vector3(0, y + 3f + 3.5f, -10.75f), new Vector3(60f, 7f, 0.3f), WallCream);
        wall.GetComponent<Renderer>().sharedMaterial = UnlitMat("Showcase_DindingKrem", new Color(0.88f, 0.8f, 0.66f));   // tanpa pencahayaan, supaya tidak gelap karena menghadap samping
        // jendela besar (skala dapur sungguhan relatif terhadap kucing: sekitar 1,2 m) di dinding kiri, ditambah tirai
        Color frameC = new Color(0.92f, 0.88f, 0.78f);
        Box("Jendela_Bingkai", env, new Vector3(-11f, y + 6.3f, -10.55f), new Vector3(10.4f, 6.2f, 0.2f), frameC).GetComponent<Renderer>().sharedMaterial = UnlitMat("Showcase_JendelaBingkai", frameC);
        Box("Jendela_Kaca", env, new Vector3(-11f, y + 6.3f, -10.42f), new Vector3(9.4f, 5.2f, 0.1f), new Color(0.78f, 0.9f, 0.96f)).GetComponent<Renderer>().sharedMaterial = UnlitMat("Showcase_JendelaKaca", new Color(0.78f, 0.9f, 0.96f));
        Box("Jendela_PalangV", env, new Vector3(-11f, y + 6.3f, -10.36f), new Vector3(0.35f, 5.2f, 0.1f), frameC).GetComponent<Renderer>().sharedMaterial = UnlitMat("Showcase_JendelaBingkai", frameC);
        Box("Jendela_PalangH", env, new Vector3(-11f, y + 6.3f, -10.35f), new Vector3(9.4f, 0.35f, 0.1f), frameC).GetComponent<Renderer>().sharedMaterial = UnlitMat("Showcase_JendelaBingkai", frameC);
        Color curtainC = new Color(0.9f, 0.55f, 0.55f);
        foreach (float cx in new[] { -16.6f, -5.4f })
            Box("Jendela_Tirai", env, new Vector3(cx, y + 6.3f, -10.3f), new Vector3(1.8f, 6.6f, 0.2f), curtainC).GetComponent<Renderer>().sharedMaterial = UnlitMat("Showcase_Tirai", curtainC);
        // rak gantung kayu di dinding kanan, berisi toples besar
        Box("Rak_Gantung", env, new Vector3(13.5f, y + 5.1f, -10.2f), new Vector3(12f, 0.35f, 1.2f), new Color(0.6f, 0.42f, 0.26f));
        for (int i = 0; i < 4; i++)
            Place(KonterDir + "Batch3_Dekorasi/ktr_prop_toples.fbx", env, new Vector3(9.3f + i * 2.8f, y + 5.3f, -10.1f), 0f, 1.4f);
        // lampu gantung
        Box("Lampu_Kabel", env, new Vector3(1f, y + 8.4f, -9.2f), new Vector3(0.08f, 4.8f, 0.08f), new Color(0.2f, 0.2f, 0.2f));
        Transform lamp = Box("Lampu", env, new Vector3(1f, y + 5.9f, -9.2f), new Vector3(2.6f, 1.2f, 2.6f), new Color(1f, 0.86f, 0.5f));
        lamp.GetComponent<Renderer>().sharedMaterial = UnlitMat("Showcase_Lampu", new Color(1f, 0.84f, 0.5f));
        // lantai sumur di bawah papan (di bawah sudut miring maksimum), lebih gelap supaya terbaca sebagai kedalaman
        for (int x = -10; x <= 10; x += 4)
            for (float z = -8.5f; z <= 7.5f; z += 4f)
                Place(KonterDir + "Batch2_Lingkungan/ktr_env_konter.fbx", env, new Vector3(x, y - 3.6f, z), 0f, 1f, null, WellTint, true);
        // jalur konter sempit di belakang papan (menutup lantai putih yang terlihat di antara papan dan backsplash)
        Box("Konter_Belakang", env, new Vector3(0f, y - 0.25f, -10.1f), new Vector3(60f, 0.5f, 1.3f), CounterTint)
            .GetComponent<Renderer>().sharedMaterial = UnlitMat("Showcase_KonterBelakang", new Color(0.55f, 0.63f, 0.76f));
        // dasar konter depan (menutup celah lantai putih di antara ubin depan dan ubin samping)
        Box("Konter_Depan_Dasar", env, new Vector3(0f, y - 0.35f, 15.5f), new Vector3(40f, 0.5f, 12f), CounterTint)
            .GetComponent<Renderer>().sharedMaterial = UnlitMat("Showcase_KonterDepanDasar", new Color(0.5f, 0.58f, 0.72f));
        // ubin samping mulai di luar tepi papan (12,6) supaya papan yang miring tidak menembus ubin; kaki kucing (x=14) tetap di atas ubin
        for (int i = 0; i < 4; i++)
            foreach (int sign in new[] { -1, 1 })
                for (float z = -8.5f; z <= 11.5f; z += 4f)
                    Place(KonterDir + "Batch2_Lingkungan/ktr_env_konter.fbx", env, new Vector3(sign * (14.7f + 4f * i), y, z), 0f, 1f, null, CounterTint, true);
        // baris ubin depan di tengah (di bawah deretan props depan; papan tidak mencapai sini)
        for (int x = -8; x <= 8; x += 4)
            Place(KonterDir + "Batch2_Lingkungan/ktr_env_konter.fbx", env, new Vector3(x, y, 11.5f), 0f, 1f, null, CounterTint, true);
        Place(KonterDir + "Batch2_Lingkungan/ktr_env_rak_bumbu.fbx", env, new Vector3(5, y + 0.9f, -9.9f), 0f, 1f);   // rak menempel di dinding, bukan menumpuk di counter

        string d3 = KonterDir + "Batch3_Dekorasi/";
        // dua klaster props belakang, sisanya sengaja kosong (aturan 70/30)
        // klaster kiri: toples, spons, piring
        Place(d3 + "ktr_prop_toples.fbx", env, new Vector3(-10f, y, -10.0f), 0f, 1.3f);
        Place(d3 + "ktr_prop_spons.fbx", env, new Vector3(-12.6f, y, -9.9f), 12f, 1.3f);
        Place("Assets/Mesh/Piring.fbx", env, new Vector3(-7.4f, y, -9.4f), 0f, 0.45f);
        // klaster kanan: botol saus, tomat, telur, cangkir
        Place(d3 + "ktr_prop_botol_saus.fbx", env, new Vector3(9.5f, y, -10.0f), 0f, 1.4f);
        Place(d3 + "ktr_prop_tomat.fbx", env, new Vector3(11.4f, y, -9.5f), 0f, 1f);
        Place(d3 + "ktr_prop_telur.fbx", env, new Vector3(12.4f, y, -9.2f), 20f, 1f);
        Place("Assets/Mesh/Cangkir.fbx", env, new Vector3(7.4f, y, -9.4f), 0f, 0.55f);
        // props di sisi kucing (area baru yang tadinya kosong)
        Place(d3 + "ktr_prop_toples.fbx", env, new Vector3(20f, y, -6f), 0f, 1.3f);
        Place(d3 + "ktr_prop_tomat.fbx", env, new Vector3(-19f, y, 1f), 40f, 1.2f);
        Place(d3 + "ktr_prop_botol_saus.fbx", env, new Vector3(-20f, y, -6f), 0f, 1.3f);
        Place(d3 + "ktr_prop_spons.fbx", env, new Vector3(-18f, y, 9f), 15f, 1.2f);
        Place("Assets/Mesh/Mangkuk_Ikan.fbx", env, new Vector3(20f, y, 10f), 0f, 1f);

        // ---- props dapur baru (Batch4) ----
        string d4 = KonterDir + "Batch4_Dapur/";
        Place(d4 + "ktr_prop_rak_perkakas.fbx", env, new Vector3(-3f, y + 2.4f, -10.4f), 0f, 0.8f);
        Place(d4 + "ktr_prop_keranjang.fbx", env, new Vector3(16.5f, y, 10.8f), 0f, 0.6f, null, new Color(0.97f, 0.59f, 0.24f));
        Place(d4 + "ktr_prop_keranjang.fbx", env, new Vector3(-16.5f, y, 10.8f), 180f, 0.6f, null, new Color(0.47f, 0.59f, 0.9f));
        Place(d3 + "ktr_prop_toples.fbx", env, new Vector3(-10f, y, 10.2f), 0f, 1.5f, d4 + "ktr_prop_toples_teri.png");
        Place(d4 + "ktr_prop_kain_lap.fbx", env, new Vector3(-4.5f, y, 10.2f), 8f, 1f);
        Place(d4 + "ktr_prop_susu_tumpah.fbx", env, new Vector3(1.5f, y, 10.2f), 0f, 1f);
        var panci = Place(d4 + "ktr_prop_panci.fbx", env, new Vector3(8f, y, 10.2f), 0f, 1f);
        if (panci != null) panci.AddComponent<PotSteam>();
        return env;
    }

    static Transform Box(string name, Transform parent, Vector3 pos, Vector3 size, Color c)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = size;
        go.GetComponent<Renderer>().sharedMaterial = ColorMat("Showcase_" + ColorUtility.ToHtmlStringRGB(c), c);
        return go.transform;
    }

    static Material UnlitMat(string name, Color c)
    {
        string path = MatDir + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find("Unlit/Color")); AssetDatabase.CreateAsset(m, path); }
        m.shader = Shader.Find("Unlit/Color");
        m.color = c;
        EditorUtility.SetDirty(m);
        return m;
    }

    static Material ColorMat(string name, Color c)
    {
        string path = MatDir + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find("Standard")); AssetDatabase.CreateAsset(m, path); }
        m.color = c;
        m.SetFloat("_Glossiness", 0.1f);
        EditorUtility.SetDirty(m);
        return m;
    }

    static GameObject Place(string fbxPath, Transform parent, Vector3 pos, float yaw, float scale, string texOverride = null, Color? tint = null, bool tintAll = false)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
        if (prefab == null) { Debug.LogWarning("Showcase: model tidak ada: " + fbxPath); return null; }
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        go.transform.rotation = Quaternion.Euler(0, yaw, 0);
        go.transform.localScale = Vector3.one * scale;

        // tiap renderer memakai PNG bernama sama dengan node mesh-nya, atau PNG di samping FBX
        string dir = Path.GetDirectoryName(fbxPath).Replace('\\', '/') + "/";
        string baseName = Path.GetFileNameWithoutExtension(fbxPath);
        foreach (Renderer r in go.GetComponentsInChildren<Renderer>())
        {
            string png = texOverride;
            if (png == null)
            {
                string byNode = dir + r.name + ".png";
                png = AssetDatabase.LoadAssetAtPath<Texture2D>(byNode) != null ? byNode : dir + baseName + ".png";
            }
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(png);
            if (tex == null) continue;
            bool tinted = tint.HasValue && (tintAll || r.name.EndsWith("Bantal"));
            string suffix = tinted ? "_" + ColorUtility.ToHtmlStringRGB(tint.Value) : "";
            string mp = MatDir + "Showcase_" + Path.GetFileNameWithoutExtension(png) + suffix + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(mp);
            if (m == null) { m = new Material(Shader.Find("Standard")); AssetDatabase.CreateAsset(m, mp); }
            m.SetTexture("_MainTex", tex);
            m.color = tinted ? tint.Value : Color.white;
            m.SetFloat("_Glossiness", r.name.EndsWith("Genangan") ? 0.85f : 0.15f);
            EditorUtility.SetDirty(m);
            var arr = r.sharedMaterials;
            for (int i = 0; i < arr.Length; i++) arr[i] = m;
            r.sharedMaterials = arr;
        }
        return go;
    }
}
