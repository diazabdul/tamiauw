using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Blob minyak kartun untuk zona licin (Genangan): genangan pipih bertepi bergelombang, amber bening,
// kilau putih melengkung dan gelembung. Hanya tampilan; collider dan TablePlaneZone tidak disentuh.
public static class OilBlobBuilder
{
    const string Dir = "Assets/MazeRivals/Materials/Blob";
    const string TexPath = Dir + "/minyak.png";
    const string MeshPath = Dir + "/Minyak_Mesh.asset";
    const string MatPath = Dir + "/Minyak.mat";
    const float Rmax = 2.45f;   // jangkauan terjauh blob; dipakai untuk pemetaan UV

    [MenuItem("Tools/Maze Rivals/Buat Blob Minyak (Level UTS)", priority = 35)]
    static void Menu()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/Level_Playable_UTS.unity", OpenSceneMode.Single);
        GameObject pivotGO = GameObject.Find("MejaPivot");
        if (pivotGO == null) { Debug.LogWarning("MejaPivot tidak ditemukan."); return; }
        Apply(pivotGO.transform);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("Blob minyak diterapkan dan scene disimpan.");
    }

    public static void Apply(Transform pivot)
    {
        Shader toon = Shader.Find("MazeRivals/ToonLit");
        if (toon == null) { Debug.LogWarning("Shader MazeRivals/ToonLit tidak ditemukan."); return; }
        EnsureFolder("Assets/MazeRivals/Materials"); EnsureFolder(Dir);

        File.WriteAllBytes(TexPath, MakeTex(512).EncodeToPNG());
        AssetDatabase.ImportAsset(TexPath, ImportAssetOptions.ForceUpdate);
        var imp = (TextureImporter)AssetImporter.GetAtPath(TexPath);
        imp.wrapMode = TextureWrapMode.Clamp; imp.mipmapEnabled = true; imp.SaveAndReimport();
        Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(TexPath);

        var mat = AssetDatabase.LoadAssetAtPath<Material>(MatPath);
        if (mat == null) { mat = new Material(toon); AssetDatabase.CreateAsset(mat, MatPath); }
        mat.shader = toon; mat.SetTexture("_MainTex", tex); mat.SetColor("_Color", Color.white);
        mat.SetFloat("_Floor", 0.8f);   // hampir tanpa bayangan: cairan terlihat cerah dan bersih
        EditorUtility.SetDirty(mat);

        Material bubbleM = MakeBubbleMaterial();

        Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(MeshPath);
        if (mesh != null) AssetDatabase.DeleteAsset(MeshPath);
        mesh = MakeBlobMesh();
        AssetDatabase.CreateAsset(mesh, MeshPath);

        int n = 0;
        foreach (Transform t in pivot.GetComponentsInChildren<Transform>(true))
        {
            if (t == null || t.name != "Genangan") continue;
            foreach (Renderer r in t.GetComponentsInChildren<Renderer>(true))
                if (r.name != "Blob_Minyak") r.enabled = false;
            Transform old = t.Find("Blob_Minyak");
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var g = new GameObject("Blob_Minyak");
            g.transform.SetParent(t, false);
            g.transform.localPosition = new Vector3(0f, 0.08f, 0f);
            g.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = g.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            var bub = g.AddComponent<OilBubbles>();
            bub.material = bubbleM;
            n++;
        }
        AssetDatabase.SaveAssets();
        Debug.Log("Blob minyak: " + n + " genangan diperbarui.");
    }

    // Material gelembung: Sprites/Default (transparan, warna dari _Color per objek)
    static Material MakeBubbleMaterial()
    {
        string tp = Dir + "/gelembung.png", mp = Dir + "/Gelembung.mat";
        int n = 128; var px = new Color32[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float u = (x + .5f) / n * 2f - 1f, v = (y + .5f) / n * 2f - 1f, d = Mathf.Sqrt(u * u + v * v);
                Color32 c = new Color32(0, 0, 0, 0);
                if (d < 0.94f) c = new Color32(255, 236, 160, 90);            // isi tipis amber
                if (d < 0.94f && d > 0.80f) c = new Color32(222, 140, 30, 255); // tepi
                float hd = Mathf.Sqrt((u + .35f) * (u + .35f) + (v - .35f) * (v - .35f));
                if (hd < 0.17f) c = new Color32(255, 252, 235, 255);          // kilau
                px[y * n + x] = c;
            }
        var t = new Texture2D(n, n, TextureFormat.RGBA32, false);
        t.SetPixels32(px); t.Apply();
        File.WriteAllBytes(tp, t.EncodeToPNG());
        AssetDatabase.ImportAsset(tp, ImportAssetOptions.ForceUpdate);
        var imp = (TextureImporter)AssetImporter.GetAtPath(tp);
        imp.alphaIsTransparency = true; imp.wrapMode = TextureWrapMode.Clamp; imp.SaveAndReimport();
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(tp);
        var m = AssetDatabase.LoadAssetAtPath<Material>(mp);
        if (m == null) { m = new Material(Shader.Find("Sprites/Default")); AssetDatabase.CreateAsset(m, mp); }
        m.shader = Shader.Find("Sprites/Default"); m.mainTexture = tex; m.color = Color.white;
        EditorUtility.SetDirty(m);
        return m;
    }

    static float Radius(float a)
    {
        return 2.0f * (1f + 0.11f * Mathf.Sin(3f * a + 1.0f) + 0.07f * Mathf.Sin(5f * a + 2.0f) + 0.05f * Mathf.Sin(2f * a + 0.4f));
    }

    static Mesh MakeBlobMesh()
    {
        const int seg = 64;
        var vs = new Vector3[seg + 1]; var uv = new Vector2[seg + 1]; var tri = new int[seg * 3];
        vs[0] = Vector3.zero; uv[0] = new Vector2(0.5f, 0.5f);
        for (int i = 0; i < seg; i++)
        {
            float a = i * Mathf.PI * 2f / seg, r = Radius(a);
            var p = new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
            vs[i + 1] = p;
            uv[i + 1] = new Vector2(p.x / (2f * Rmax) + 0.5f, p.z / (2f * Rmax) + 0.5f);
            int j = (i + 1) % seg;
            // menghadap atas
            tri[i * 3] = 0; tri[i * 3 + 1] = j + 1; tri[i * 3 + 2] = i + 1;
        }
        var m = new Mesh { name = "Minyak_Mesh", vertices = vs, uv = uv, triangles = tri };
        var ns = new Vector3[vs.Length]; for (int i = 0; i < ns.Length; i++) ns[i] = Vector3.up;
        m.normals = ns; m.RecalculateBounds();
        return m;
    }

    // Tekstur minyak, koordinat (u,v) sama dengan UV mesh: u ke +X, v ke +Z. Layar-kiri = +X, layar-atas = -Z.
    static Texture2D MakeTex(int n)
    {
        var px = new Color32[n * n];
        Color32 ink = new Color32(110, 62, 18, 255);
        Color32 edge = new Color32(222, 140, 30, 255);
        Color32 body = new Color32(255, 196, 58, 255);
        Color32 light = new Color32(255, 222, 110, 255);
        Color32 white = new Color32(255, 252, 235, 255);
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float u = (x + 0.5f) / n, v = (y + 0.5f) / n;
                float wx = (u - 0.5f) * 2f * Rmax, wz = (v - 0.5f) * 2f * Rmax;
                float ang = Mathf.Atan2(wz, wx); if (ang < 0) ang += Mathf.PI * 2f;
                float R = Radius(ang), d = Mathf.Sqrt(wx * wx + wz * wz) / R;   // 1 = tepi blob
                Color32 c = body;
                if (d > 1.02f) c = ink;
                else if (d > 0.94f) c = ink;
                else if (d > 0.80f) c = edge;
                else if (d < 0.55f) c = light;
                // kilau putih melengkung (busur) di sisi layar-kiri-atas = +X, -Z
                float cx = 0.9f, cz = -0.45f;                      // pusat busur (world)
                float dd = Mathf.Sqrt((wx - cx) * (wx - cx) + (wz - cz) * (wz - cz));
                float angle = Mathf.Atan2(wz - cz, wx - cx) * Mathf.Rad2Deg;
                if (d < 0.9f && dd > 0.55f && dd < 0.72f && angle > 160f || (d < 0.9f && dd > 0.55f && dd < 0.72f && angle < -150f)) c = white;
                // titik kilau kecil
                if (Dist(wx, wz, 0.9f, -0.05f) < 0.10f) c = white;
                if (Dist(wx, wz, 1.15f, -0.85f) < 0.06f) c = white;
                // gelembung: lingkaran terang dengan tepi
                Bubble(ref c, wx, wz, -0.8f, 0.6f, 0.26f, edge, light);
                Bubble(ref c, wx, wz, -0.25f, 0.95f, 0.15f, edge, light);
                Bubble(ref c, wx, wz, -1.2f, -0.2f, 0.12f, edge, light);
                px[y * n + x] = c;
            }
        var t = new Texture2D(n, n, TextureFormat.RGBA32, false);
        t.SetPixels32(px); t.Apply();
        return t;
    }

    static float Dist(float x, float z, float cx, float cz) { return Mathf.Sqrt((x - cx) * (x - cx) + (z - cz) * (z - cz)); }

    static void Bubble(ref Color32 c, float x, float z, float cx, float cz, float r, Color32 rim, Color32 fill)
    {
        float d = Dist(x, z, cx, cz);
        if (c.a == 0) return;
        if (d < r) c = d > r * 0.82f ? rim : fill;
        if (Dist(x, z, cx + r * 0.3f, cz - r * 0.3f) < r * 0.22f) c = new Color32(255, 252, 235, 255);
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        AssetDatabase.CreateFolder(Path.GetDirectoryName(path).Replace('\\', '/'), Path.GetFileName(path));
    }
}
