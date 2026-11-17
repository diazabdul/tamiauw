using System.IO;
using UnityEditor;
using UnityEngine;

// Membuat variasi material papan (tekstur + material), TANPA menerapkannya ke scene.
// Tata letak UV mengikuti ktr_board_talenan.fbx (lihat BoardStyleBuilder.MakeMint): permukaan atas = baris 3..733 dari atas,
// bevel = baris 768..850, sisi dan bawah = sisanya.
// Hasil: Assets/MazeRivals/Materials/Papan/Variasi/*.mat dan Assets/MazeRivals/Textures/Papan/Variasi/*.png
public static class BoardVariantsBuilder
{
    const string TexDir = "Assets/MazeRivals/Textures/Papan/Variasi";
    const string MatDir = "Assets/MazeRivals/Materials/Papan/Variasi";

    [MenuItem("Tools/Maze Rivals/Buat Variasi Material Papan (tanpa apply)", priority = 34)]
    static void Menu()
    {
        Shader toon = Shader.Find("MazeRivals/ToonLit");
        if (toon == null) { Debug.LogWarning("Shader MazeRivals/ToonLit tidak ditemukan."); return; }
        EnsureFolder("Assets/MazeRivals/Textures/Papan"); EnsureFolder(TexDir);
        EnsureFolder("Assets/MazeRivals/Materials/Papan"); EnsureFolder(MatDir);

        Make(toon, "Papan_Kayu", MakeWood(1024));
        Make(toon, "Papan_BiruSusu", MakeDots(1024,
            field: new Color32(150, 200, 245, 255), dot: new Color32(120, 176, 232, 255),
            rim: new Color32(255, 244, 214, 255), side: new Color32(238, 222, 184, 255), line: new Color32(52, 36, 60, 255)));
        AssetDatabase.SaveAssets();
        Debug.Log("Variasi material papan dibuat di " + MatDir + " (tidak diterapkan ke scene).");
    }

    static void Make(Shader toon, string name, Texture2D tex)
    {
        string tp = TexDir + "/" + name.ToLower() + ".png";
        File.WriteAllBytes(tp, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(tp, ImportAssetOptions.ForceUpdate);
        var imp = (TextureImporter)AssetImporter.GetAtPath(tp);
        imp.wrapMode = TextureWrapMode.Clamp; imp.filterMode = FilterMode.Bilinear; imp.mipmapEnabled = true;
        imp.SaveAndReimport();
        var t = AssetDatabase.LoadAssetAtPath<Texture2D>(tp);
        string mp = MatDir + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(mp);
        if (m == null) { m = new Material(toon); AssetDatabase.CreateAsset(m, mp); }
        m.shader = toon; m.SetTexture("_MainTex", t); m.SetColor("_Color", Color.white);
        EditorUtility.SetDirty(m);
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        AssetDatabase.CreateFolder(Path.GetDirectoryName(path).Replace('\\', '/'), Path.GetFileName(path));
    }

    // Region helper: 0 = permukaan atas, 1 = bevel, 2 = sisi/bawah
    static int Region(int yi, float k)
    {
        if (yi >= Mathf.RoundToInt(3 * k) && yi <= Mathf.RoundToInt(733 * k)) return 0;
        if (yi >= Mathf.RoundToInt(768 * k) && yi <= Mathf.RoundToInt(850 * k)) return 1;
        return yi < Mathf.RoundToInt(3 * k) ? 1 : 2;
    }

    static Texture2D MakeDots(int n, Color32 field, Color32 dot, Color32 rim, Color32 side, Color32 line)
    {
        float k = n / 1024f;
        int top0 = Mathf.RoundToInt(3 * k), top1 = Mathf.RoundToInt(733 * k);
        int band = Mathf.RoundToInt(30 * k), ln = Mathf.Max(3, Mathf.RoundToInt(5 * k));
        int step = Mathf.RoundToInt(64 * k); float dotR = 9.5f * k;
        var px = new Color32[n * n];
        for (int yi = 0; yi < n; yi++)
            for (int x = 0; x < n; x++)
            {
                Color32 c;
                int r = Region(yi, k);
                if (r == 0)
                {
                    int e = Mathf.Min(Mathf.Min(x, n - 1 - x), Mathf.Min(yi - top0, top1 - yi));
                    if (e < ln) c = line; else if (e < band) c = rim; else if (e < band + ln) c = line;
                    else
                    {
                        c = field; int ly = yi - top0, row = ly / step;
                        float ox = (row % 2 == 0) ? 0 : step * 0.5f;
                        float cx = Mathf.Floor((x - ox) / step) * step + ox + step * 0.5f, cy = row * step + step * 0.5f;
                        float dx = x - cx, dy = ly - cy;
                        if (dx * dx + dy * dy < dotR * dotR) c = dot;
                    }
                }
                else c = r == 1 ? rim : side;
                px[(n - 1 - yi) * n + x] = c;
            }
        return Build(n, px);
    }

    // Kayu kartun: papan melintang bergaris serat lembut, list kayu lebih gelap di tepi
    static Texture2D MakeWood(int n)
    {
        float k = n / 1024f;
        int top0 = Mathf.RoundToInt(3 * k), top1 = Mathf.RoundToInt(733 * k);
        int band = Mathf.RoundToInt(30 * k), ln = Mathf.Max(3, Mathf.RoundToInt(5 * k));
        Color32 line = new Color32(70, 42, 28, 255);
        Color32[] plank = {
            new Color32(236, 178, 112, 255), new Color32(226, 166, 100, 255),
            new Color32(241, 188, 124, 255), new Color32(230, 172, 106, 255) };
        Color32 rimWood = new Color32(176, 112, 66, 255), sideWood = new Color32(150, 94, 54, 255), bevelWood = new Color32(196, 128, 76, 255);
        int plankH = Mathf.RoundToInt(146 * k);          // ~5 papan melintang di permukaan atas
        var px = new Color32[n * n];
        for (int yi = 0; yi < n; yi++)
            for (int x = 0; x < n; x++)
            {
                int r = Region(yi, k);
                Color32 c;
                if (r == 0)
                {
                    int ly = yi - top0;
                    int e = Mathf.Min(Mathf.Min(x, n - 1 - x), Mathf.Min(ly, top1 - top0 - ly));
                    int pi = Mathf.Min(ly / plankH, 4);
                    if (e < ln) c = line;
                    else if (e < band) c = Grain(rimWood, x, yi, 0.5f);
                    else if (e < band + ln) c = line;
                    else
                    {
                        int inPlank = ly - pi * plankH;
                        if (inPlank < Mathf.Max(3, Mathf.RoundToInt(4 * k)) && pi > 0) c = new Color32(150, 92, 54, 255);   // celah antar papan
                        else c = Grain(plank[pi % 4], x + pi * 211, yi, 1f);
                    }
                }
                else if (r == 1) c = Grain(bevelWood, x, yi, 0.6f);
                else c = Grain(sideWood, x, yi, 0.6f);
                px[(n - 1 - yi) * n + x] = c;
            }
        return Build(n, px);
    }

    // serat: garis horizontal samar memakai noise yang memanjang di arah x
    static Color32 Grain(Color32 b, int x, int y, float amt)
    {
        float g = Mathf.PerlinNoise(x * 0.004f, y * 0.12f) - 0.5f;
        float g2 = Mathf.PerlinNoise(x * 0.015f + 40f, y * 0.35f) - 0.5f;
        float f = 1f + (g * 0.22f + g2 * 0.10f) * amt;
        return new Color32((byte)Mathf.Clamp(b.r * f, 0, 255), (byte)Mathf.Clamp(b.g * f, 0, 255), (byte)Mathf.Clamp(b.b * f, 0, 255), 255);
    }

    static Texture2D Build(int n, Color32[] px)
    {
        var t = new Texture2D(n, n, TextureFormat.RGBA32, false);
        t.SetPixels32(px); t.Apply();
        return t;
    }
}
