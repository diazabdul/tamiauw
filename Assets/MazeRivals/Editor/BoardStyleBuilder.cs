using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Gaya papan "Mint & Krem" (opsi C): tekstur papan mint bertitik, rim krem, obstacle kuning dan pink, pad finish putih dengan ikan.
// Hanya mengubah tampilan (material dan tekstur) untuk objek di bawah MejaPivot; collider dan ukuran tidak disentuh.
public static class BoardStyleBuilder
{
    const string TexDir = "Assets/MazeRivals/Textures/Papan";
    const string MatDir = "Assets/MazeRivals/Materials/Papan";

    static readonly Color32 Mint = new Color32(150, 225, 190, 255);
    static readonly Color32 MintDot = new Color32(120, 205, 165, 255);
    static readonly Color32 Cream = new Color32(255, 244, 214, 255);
    static readonly Color32 Ink = new Color32(52, 36, 60, 255);
    static readonly Color32 Pink = new Color32(255, 110, 140, 255);
    static readonly Color32 FishOrange = new Color32(255, 160, 60, 255);

    [MenuItem("Tools/Maze Rivals/Terapkan Gaya Papan Mint (Level UTS)", priority = 33)]
    static void Menu()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/Level_Playable_UTS.unity", OpenSceneMode.Single);
        GameObject pivotGO = GameObject.Find("MejaPivot");
        if (pivotGO == null) { Debug.LogWarning("MejaPivot tidak ditemukan."); return; }
        Apply(pivotGO.transform);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("Gaya papan Mint & Krem diterapkan dan scene disimpan.");
    }

    public static void Apply(Transform pivot)
    {
        Shader toon = Shader.Find("MazeRivals/ToonLit");
        if (toon == null) { Debug.LogWarning("Shader MazeRivals/ToonLit tidak ditemukan."); return; }
        EnsureFolder("Assets/MazeRivals/Textures"); EnsureFolder(TexDir);
        EnsureFolder("Assets/MazeRivals/Materials"); EnsureFolder(MatDir);

        Texture2D mintTex = SaveTex("papan_mint", MakeMint(1024), TextureWrapMode.Clamp);
        Texture2D finishTex = SaveTex("finish_ikan", MakeFinish(512), TextureWrapMode.Clamp);

        Material boardM = Mat(toon, "Papan_Mint", mintTex, Color.white);
        Material rimM = Mat(toon, "Papan_RimKrem", null, new Color32(255, 244, 214, 255));
        Material obYellow = Mat(toon, "Obstacle_Kuning", null, new Color32(255, 200, 90, 255));
        Material obPink = Mat(toon, "Obstacle_Pink", null, new Color32(255, 140, 150, 255));
        Material finishM = Mat(toon, "Finish_Ikan", finishTex, Color.white);

        int n = 0;
        foreach (Renderer r in pivot.GetComponentsInChildren<Renderer>(true))
        {
            string nm = r.name;
            if (r is ParticleSystemRenderer || r is SpriteRenderer) continue;
            bool isBoard = false;
            foreach (Material m in r.sharedMaterials)
                if (m != null && m.name.Contains("board_talenan")) isBoard = true;
            if (isBoard) { Set(r, boardM); n++; }
            else if (nm.StartsWith("Pagar_")) { Set(r, rimM); n++; }
            else if (nm == "Pembatas_1") { Set(r, obYellow); n++; }
            else if (nm == "Pembatas_2") { Set(r, obPink); n++; }
            else if (nm == "Visual" && r.transform.parent != null && r.transform.parent.name == "Zona_Finish") { Set(r, finishM); n++; }
        }
        AssetDatabase.SaveAssets();
        Debug.Log("Gaya papan Mint: " + n + " renderer diperbarui.");
    }

    static void Set(Renderer r, Material m)
    {
        var arr = new Material[r.sharedMaterials.Length];
        for (int i = 0; i < arr.Length; i++) arr[i] = m;
        r.sharedMaterials = arr;
    }

    static Material Mat(Shader toon, string name, Texture2D tex, Color col)
    {
        string path = MatDir + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(toon); AssetDatabase.CreateAsset(m, path); }
        m.shader = toon;
        m.SetTexture("_MainTex", tex);
        m.SetColor("_Color", col);
        EditorUtility.SetDirty(m);
        return m;
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }

    static Texture2D SaveTex(string name, Texture2D t, TextureWrapMode wrap)
    {
        string path = TexDir + "/" + name + ".png";
        File.WriteAllBytes(path, t.EncodeToPNG());
        Object.DestroyImmediate(t);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        imp.wrapMode = wrap;
        imp.filterMode = FilterMode.Bilinear;
        imp.mipmapEnabled = true;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    // ---------- pembuatan tekstur ----------
    static Texture2D MakeMint(int n)
    {
        var px = new Color32[n * n];
        int rim = n * 4 / 100;          // lebar rim krem
        int line = Mathf.Max(4, n / 170);
        int step = n / 16;
        float dotR = n / 140f;
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                int e = Mathf.Min(Mathf.Min(x, n - 1 - x), Mathf.Min(y, n - 1 - y));
                Color32 c;
                if (e < line) c = Ink;
                else if (e < rim) c = Cream;
                else if (e < rim + line) c = Ink;
                else
                {
                    c = Mint;
                    int row = y / step;
                    float ox = (row % 2 == 0) ? 0 : step * 0.5f;
                    float cx = Mathf.Floor((x - ox) / step) * step + ox + step * 0.5f;
                    float cy = row * step + step * 0.5f;
                    float dx = x - cx, dy = y - cy;
                    if (dx * dx + dy * dy < dotR * dotR * 2.2f) c = MintDot;
                }
                px[y * n + x] = c;
            }
        var t = new Texture2D(n, n, TextureFormat.RGBA32, false);
        t.SetPixels32(px); t.Apply();
        return t;
    }

    static Texture2D MakeFinish(int n)
    {
        var px = new Color32[n * n];
        int band = n / 7;
        int cell = n / 14;
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                int e = Mathf.Min(Mathf.Min(x, n - 1 - x), Mathf.Min(y, n - 1 - y));
                Color32 c = new Color32(255, 255, 255, 255);
                if (e < n / 70) c = Ink;
                else if (e < band) c = (((x / cell) + (y / cell)) % 2 == 0) ? Pink : new Color32(255, 255, 255, 255);
                else if (e < band + n / 70) c = Ink;
                px[y * n + x] = c;
            }
        // ikan di tengah: badan elips, ekor segitiga, mata
        float cx = n * 0.45f, cy = n * 0.5f, rx = n * 0.22f, ry = n * 0.13f;
        float tx = cx + rx * 0.8f;
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float ex = (x - cx) / rx, ey = (y - cy) / ry;
                float d = ex * ex + ey * ey;
                bool body = d < 1f, bodyEdge = d < 1.12f;
                float dxT = x - tx;
                bool tail = dxT > 0 && dxT < n * 0.2f && Mathf.Abs(y - cy) < dxT * 0.9f;
                bool tailEdge = dxT > -2 && dxT < n * 0.2f + 6 && Mathf.Abs(y - cy) < dxT * 0.9f + 6;
                float eyeX = x - (cx - rx * 0.45f), eyeY = y - (cy + ry * 0.2f);
                bool eye = eyeX * eyeX + eyeY * eyeY < (n * 0.02f) * (n * 0.02f);
                if (eye) px[y * n + x] = Ink;
                else if (body || tail) px[y * n + x] = FishOrange;
                else if (bodyEdge || tailEdge) px[y * n + x] = Ink;
            }
        var t = new Texture2D(n, n, TextureFormat.RGBA32, false);
        t.SetPixels32(px); t.Apply();
        return t;
    }
}
