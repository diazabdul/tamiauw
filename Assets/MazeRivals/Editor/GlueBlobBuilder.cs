using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Blob lem kartun untuk zona lengket (Busa_Sabun_*): gundukan putih susu menggembung, tepi membulat tebal,
// beberapa tetesan menjuntai di pinggir, gelembung kecil. Hanya tampilan; collider dan TablePlaneZone tidak disentuh.
public static class GlueBlobBuilder
{
    const string Dir = "Assets/MazeRivals/Materials/Blob";
    const string TexPath = Dir + "/lem.png";
    const string MeshPath = Dir + "/Lem_Mesh.asset";
    const string MatPath = Dir + "/Lem.mat";
    const float Rmax = 2.0f;
    const float Height = 0.42f;

    [MenuItem("Tools/Maze Rivals/Buat Blob Lem (Level UTS)", priority = 36)]
    static void Menu()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/Level_Playable_UTS.unity", OpenSceneMode.Single);
        GameObject pivotGO = GameObject.Find("MejaPivot");
        if (pivotGO == null) { Debug.LogWarning("MejaPivot tidak ditemukan."); return; }
        Apply(pivotGO.transform);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("Blob lem diterapkan dan scene disimpan.");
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
        mat.SetFloat("_Floor", 0.62f);
        EditorUtility.SetDirty(mat);

        Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(MeshPath);
        if (mesh != null) AssetDatabase.DeleteAsset(MeshPath);
        mesh = MakeMesh();
        AssetDatabase.CreateAsset(mesh, MeshPath);

        Material dotM = MakeDotMaterial();
        int n = 0;
        foreach (Transform t in pivot.GetComponentsInChildren<Transform>(true))
        {
            if (t == null || !t.name.StartsWith("Busa_Sabun_")) continue;
            foreach (Renderer r in t.GetComponentsInChildren<Renderer>(true))
                if (r.name != "Blob_Lem") r.enabled = false;
            Transform old = t.Find("Blob_Lem");
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var g = new GameObject("Blob_Lem");
            g.transform.SetParent(t, false);
            g.transform.localPosition = new Vector3(0f, 0.06f, 0f);
            g.transform.localRotation = Quaternion.Euler(0f, n * 70f, 0f);   // tiap blob arahnya sedikit beda
            g.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = g.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            var fx = t.GetComponent<GlueFx>();
            if (fx != null) Object.DestroyImmediate(fx);
            fx = t.gameObject.AddComponent<GlueFx>();
            fx.dotMaterial = dotM; fx.blob = g.transform;
            n++;
        }
        AssetDatabase.SaveAssets();
        Debug.Log("Blob lem: " + n + " zona diperbarui.");
    }

    static Material MakeDotMaterial()
    {
        string tp = Dir + "/tetes_lem.png", mp = Dir + "/TetesLem.mat";
        int n = 128; var px = new Color32[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float u = (x + .5f) / n * 2f - 1f, v = (y + .5f) / n * 2f - 1f, d = Mathf.Sqrt(u * u + v * v);
                Color32 c = new Color32(0, 0, 0, 0);
                if (d < 0.95f) c = new Color32(150, 120, 120, 255);
                if (d < 0.80f) c = new Color32(255, 250, 244, 255);
                if (d < 0.80f && Mathf.Sqrt((u + .3f) * (u + .3f) + (v - .3f) * (v - .3f)) < 0.2f) c = new Color32(255, 255, 255, 255);
                if (d < 0.80f && v < -0.35f) c = new Color32(238, 226, 226, 255);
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

    // tepi bergelombang dengan tiga 'tetesan' yang menonjol
    static float Radius(float a)
    {
        float r = 1.5f * (1f + 0.06f * Mathf.Sin(4f * a + 0.7f) + 0.04f * Mathf.Sin(7f * a + 1.9f));
        r += 0.34f * Drip(a, 0.6f) + 0.26f * Drip(a, 2.5f) + 0.30f * Drip(a, 4.5f);
        return r;
    }

    static float Drip(float a, float center)
    {
        float d = Mathf.Atan2(Mathf.Sin(a - center), Mathf.Cos(a - center));
        return Mathf.Exp(-d * d / 0.05f);
    }

    static Mesh MakeMesh()
    {
        const int seg = 72, rings = 8;
        var vs = new Vector3[1 + seg * rings]; var uv = new Vector2[vs.Length];
        vs[0] = new Vector3(0f, Height, 0f); uv[0] = new Vector2(0.5f, 0.5f);
        for (int ri = 1; ri <= rings; ri++)
        {
            float t = ri / (float)rings;
            // profil kubah: naik tajam di dekat tepi, tepi membulat
            float h = Height * Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow(t, 3.2f)));
            for (int i = 0; i < seg; i++)
            {
                float a = i * Mathf.PI * 2f / seg;
                float r = Radius(a) * t;
                var p = new Vector3(Mathf.Cos(a) * r, h, Mathf.Sin(a) * r);
                int idx = 1 + (ri - 1) * seg + i;
                vs[idx] = p; uv[idx] = new Vector2(p.x / (2f * Rmax) + 0.5f, p.z / (2f * Rmax) + 0.5f);
            }
        }
        var tri = new System.Collections.Generic.List<int>();
        for (int i = 0; i < seg; i++)
        {
            int j = (i + 1) % seg;
            tri.Add(0); tri.Add(1 + j); tri.Add(1 + i);
        }
        for (int ri = 1; ri < rings; ri++)
            for (int i = 0; i < seg; i++)
            {
                int j = (i + 1) % seg;
                int a0 = 1 + (ri - 1) * seg + i, a1 = 1 + (ri - 1) * seg + j;
                int b0 = 1 + ri * seg + i, b1 = 1 + ri * seg + j;
                tri.Add(a0); tri.Add(a1); tri.Add(b1);
                tri.Add(a0); tri.Add(b1); tri.Add(b0);
            }
        var m = new Mesh { name = "Lem_Mesh", vertices = vs, uv = uv, triangles = tri.ToArray() };
        m.RecalculateNormals(); m.RecalculateBounds();
        return m;
    }

    static Texture2D MakeTex(int n)
    {
        var px = new Color32[n * n];
        Color32 ink = new Color32(150, 128, 112, 255);
        Color32 body = new Color32(255, 250, 240, 255);
        Color32 edge = new Color32(236, 226, 208, 255);
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float u = (x + 0.5f) / n, v = (y + 0.5f) / n;
                float wx = (u - 0.5f) * 2f * Rmax, wz = (v - 0.5f) * 2f * Rmax;
                float ang = Mathf.Atan2(wz, wx); if (ang < 0) ang += Mathf.PI * 2f;
                float d = Mathf.Sqrt(wx * wx + wz * wz) / Radius(ang);
                Color32 c = body;
                if (d > 0.965f) c = ink;
                else if (d > 0.86f) c = edge;
                Bubble(ref c, wx, wz, -0.35f, 0.25f, 0.20f);
                Bubble(ref c, wx, wz, 0.45f, -0.4f, 0.13f);
                Bubble(ref c, wx, wz, 0.15f, 0.7f, 0.09f);
                px[y * n + x] = c;
            }
        var t = new Texture2D(n, n, TextureFormat.RGBA32, false);
        t.SetPixels32(px); t.Apply();
        return t;
    }

    static void Bubble(ref Color32 c, float x, float z, float cx, float cz, float r)
    {
        float d = Mathf.Sqrt((x - cx) * (x - cx) + (z - cz) * (z - cz));
        if (d < r) c = d > r * 0.78f ? new Color32(196, 184, 168, 255) : new Color32(255, 255, 255, 255);
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        AssetDatabase.CreateFolder(Path.GetDirectoryName(path).Replace('\\', '/'), Path.GetFileName(path));
    }
}
