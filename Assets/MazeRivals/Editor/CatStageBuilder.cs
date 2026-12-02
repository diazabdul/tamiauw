using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Memasang kucing pemain Meja (1 model, 4 material) ke scene level yang sedang terbuka.
// Aman dijalankan ulang: objek "KucingMeja" yang lama diganti. Scene tidak disimpan otomatis.
public static class CatStageBuilder
{
    const string FbxPath = "Assets/Mesh/Kucing/kcg_kucing.fbx";
    const string TexDir = "Assets/Mesh/Kucing/";
    const string MatDir = "Assets/Mesh/Kucing/Materials";
    static readonly string[] CatIds = { "jahe", "kopi", "susu", "awan" };

    [MenuItem("Tools/Maze Rivals/Tambah Kucing Meja ke Scene Terbuka", priority = 30)]
    static void Build()
    {
        GameObject pivotGO = GameObject.Find("MejaPivot");
        if (pivotGO == null)
        {
            EditorUtility.DisplayDialog("Kucing Meja", "MejaPivot tidak ditemukan. Buka scene level (mis. Level_Wastafel) dulu.", "OK");
            return;
        }
        TableCatPresenter p = InstallCat(pivotGO.transform, true);
        if (p == null) return;
        EditorSceneManager.MarkSceneDirty(pivotGO.scene);
        Selection.activeGameObject = p.gameObject;
        Debug.Log("Kucing Meja dipasang: " + p.clips.Length + " klip, " + p.renderers.Length + " renderer. Simpan scene (Ctrl+S) lalu Play.");
    }

    // Dipakai juga oleh ShowcaseSceneBuilder. Mengembalikan null (dan menampilkan dialog) bila gagal.
    public static TableCatPresenter InstallCat(Transform pivot, bool withPerch, bool ballCat = false)
    {
        GameObject fbx = AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath);
        if (fbx == null)
        {
            EditorUtility.DisplayDialog("Kucing Meja", "Model tidak ditemukan di " + FbxPath + ". Pastikan file sudah di-pull.", "OK");
            return null;
        }

        Shader outlineShader = Shader.Find("MazeRivals/CatOutline");
        if (outlineShader == null)
        {
            EditorUtility.DisplayDialog("Kucing Meja", "Shader MazeRivals/CatOutline belum terkompilasi. Tunggu Unity selesai lalu coba lagi.", "OK");
            return null;
        }

        if (!AssetDatabase.IsValidFolder(MatDir)) AssetDatabase.CreateFolder("Assets/Mesh/Kucing", "Materials");

        // material per kucing
        var catMats = new TableCatPresenter.CatMaterial[CatIds.Length];
        for (int i = 0; i < CatIds.Length; i++)
        {
            string id = CatIds[i];
            string path = MatDir + "/Kucing_" + id + ".mat";
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find("Standard"));
                AssetDatabase.CreateAsset(m, path);
            }
            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(TexDir + "kcg_tex_" + id + ".png");
            m.SetTexture("_MainTex", tex);
            m.SetFloat("_Glossiness", 0.1f);
            m.SetFloat("_Metallic", 0f);
            EditorUtility.SetDirty(m);
            catMats[i] = new TableCatPresenter.CatMaterial { id = id, material = m };
        }

        string outPath = MatDir + "/Kucing_Outline.mat";
        Material outline = AssetDatabase.LoadAssetAtPath<Material>(outPath);
        if (outline == null)
        {
            outline = new Material(outlineShader);
            AssetDatabase.CreateAsset(outline, outPath);
        }
        outline.shader = outlineShader;
        EditorUtility.SetDirty(outline);
        AssetDatabase.SaveAssets();

        // bersihkan hasil sebelumnya
        string rootName = ballCat ? "KucingBola" : "KucingMeja";
        foreach (string n in ballCat ? new[] { rootName } : new[] { rootName, "Kucing_Perch_A", "Kucing_Perch_B" })
        {
            GameObject old = GameObject.Find(n);
            if (old != null) Object.DestroyImmediate(old);
        }

        GameObject root = new GameObject(rootName);
        TableCatPresenter presenter = root.AddComponent<TableCatPresenter>();
        presenter.isBallCat = ballCat;

        GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(fbx);
        model.name = "Kucing";
        model.transform.SetParent(root.transform, false);
        model.transform.localScale = Vector3.one * 5f;

        presenter.tablePivot = pivot;
        Animator anim = model.GetComponentInChildren<Animator>();
        if (anim == null)
        {
            // FBX tanpa Animator di prefab: pasang sendiri di akar model (klip memakai jalur relatif ke akar ini)
            anim = model.AddComponent<Animator>();
            anim.avatar = AssetDatabase.LoadAllAssetsAtPath(FbxPath).OfType<Avatar>().FirstOrDefault();
            Debug.LogWarning("Kucing: FBX tidak membawa Animator, ditambahkan manual. Avatar: " + (anim.avatar != null ? anim.avatar.name : "tidak ada"));
        }
        presenter.animator = anim;
        presenter.renderers = model.GetComponentsInChildren<Renderer>(true);
        presenter.eyesNormal = FindChild(model.transform, "Mata_Normal");
        presenter.eyesHappy = FindChild(model.transform, "Mata_Senang");
        presenter.eyesPanic = FindChild(model.transform, "Mata_Panik");
        presenter.eyesBlink = FindChild(model.transform, "Mata_Kedip");
        presenter.clips = AssetDatabase.LoadAllAssetsAtPath(FbxPath).OfType<AnimationClip>()
            .Where(c => !c.name.StartsWith("__preview__")).ToArray();
        presenter.catMaterials = catMats;
        CatFx fx = root.AddComponent<CatFx>();
        fx.model = model.transform;
        fx.ballCat = ballCat;
        if (ballCat) presenter.scarf = model.AddComponent<CatScarf>();
        RoleMarker rm = root.AddComponent<RoleMarker>();
        rm.isBall = ballCat;
        presenter.marker = rm;
        presenter.outlineMaterial = outline;

        // posisi awal di editor: Pemain A
        root.transform.position = pivot.position + (ballCat ? presenter.slotB : presenter.slotA);
        root.transform.rotation = ballCat ? Quaternion.Euler(0f, 90f - presenter.yawTowardCamera, 0f)
                                          : Quaternion.Euler(0f, -90f + presenter.yawTowardCamera, 0f);

        // alas tempat kucing duduk (lantai konter sisi kiri/kanan papan)
        if (withPerch)
        {
            BuildPerch("Kucing_Perch_A", pivot, presenter.slotA);
            BuildPerch("Kucing_Perch_B", pivot, presenter.slotB);
        }

        // tampilkan pose normal di editor
        if (presenter.eyesHappy != null) presenter.eyesHappy.SetActive(false);
        if (presenter.eyesPanic != null) presenter.eyesPanic.SetActive(false);
        if (presenter.eyesBlink != null) presenter.eyesBlink.SetActive(false);

        return presenter;
    }

    // Blok konter di sisi papan: dari lantai sampai setinggi dasar kucing, mulai di luar bingkai papan (tepi luar 12,6)
    // supaya tidak menembus papan saat miring. Memakai material lantai agar menyatu.
    static void BuildPerch(string name, Transform pivot, Vector3 slot)
    {
        float topY = pivot.position.y + slot.y;
        float height = Mathf.Max(0.5f, topY);
        float sign = Mathf.Sign(slot.x);
        const float inner = 12.9f, width = 14f, zMin = -10f, zMax = 11f;
        GameObject block = GameObject.CreatePrimitive(PrimitiveType.Cube);
        block.name = name;
        Object.DestroyImmediate(block.GetComponent<Collider>());
        block.transform.position = new Vector3(pivot.position.x + sign * (inner + width * 0.5f), topY - height * 0.5f, pivot.position.z + (zMin + zMax) * 0.5f);
        block.transform.localScale = new Vector3(width, height, zMax - zMin);

        Material mat = null;
        GameObject floor = GameObject.Find("Plane");
        if (floor != null && floor.GetComponent<Renderer>() != null) mat = floor.GetComponent<Renderer>().sharedMaterial;
        if (mat == null)
        {
            string path = MatDir + "/Kucing_Perch.mat";
            mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Standard")) { color = new Color(0.93f, 0.87f, 0.76f) };
                AssetDatabase.CreateAsset(mat, path);
            }
        }
        block.GetComponent<Renderer>().sharedMaterial = mat;
    }

    static GameObject FindChild(Transform t, string name)
    {
        foreach (Transform c in t.GetComponentsInChildren<Transform>(true))
            if (c.name == name) return c.gameObject;
        return null;
    }
}
