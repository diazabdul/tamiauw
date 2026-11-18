using System.IO;
using UnityEditor;
using UnityEngine;

// Tampilan bola jadi bola benang kartun. Hanya mengganti shader dan tekstur material BallMatPlayerA/B;
// warna per pemain tetap datang dari _Color (MaterialPropertyBlock di RoundManager), jadi gameplay tidak berubah.
public static class BallYarnBuilder
{
    const string Dir = "Assets/MazeRivals/Materials/Bola";
    const string TexPath = Dir + "/benang.png";

    [MenuItem("Tools/Maze Rivals/Buat Bola Benang", priority = 36)]
    static void Menu()
    {
        Apply();
        Debug.Log("Bola benang diterapkan ke BallMatPlayerA/B.");
    }

    public static void Apply()
    {
        Shader toon = Shader.Find("MazeRivals/ToonLit");
        if (toon == null) { Debug.LogWarning("Shader MazeRivals/ToonLit tidak ditemukan."); return; }
        if (!AssetDatabase.IsValidFolder(Dir)) AssetDatabase.CreateFolder("Assets/MazeRivals/Materials", "Bola");
        File.WriteAllText(Dir + "/.gitattributes", "*.png -filter -diff -merge binary\n");

        File.WriteAllBytes(TexPath, MakeTex(1024, 512).EncodeToPNG());
        AssetDatabase.ImportAsset(TexPath, ImportAssetOptions.ForceUpdate);
        var imp = (TextureImporter)AssetImporter.GetAtPath(TexPath);
        imp.wrapModeU = TextureWrapMode.Repeat; imp.wrapModeV = TextureWrapMode.Clamp;
        imp.mipmapEnabled = true; imp.SaveAndReimport();
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(TexPath);

        Set("Assets/MazeRivals/Materials/BallMatPlayerA.mat", toon, tex, new Color(1f, 0.5f, 0.1f));
        Set("Assets/MazeRivals/Materials/BallMatPlayerB.mat", toon, tex, new Color(0.2f, 0.5f, 1f));
        AssetDatabase.SaveAssets();
    }

    static void Set(string path, Shader toon, Texture2D tex, Color c)
    {
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { Debug.LogWarning("Material tidak ditemukan: " + path); return; }
        m.shader = toon; m.SetTexture("_MainTex", tex); m.SetColor("_Color", c);
        m.SetFloat("_Floor", 0.55f);
        EditorUtility.SetDirty(m);
    }

    // Tekstur putih/abu: diwarnai oleh _Color pemain. Pita-pita benang melingkar yang saling silang,
    // dibuat tebal dan sederhana agar tetap terbaca pada bola yang kecil.
    static Texture2D MakeTex(int w, int h)
    {
        Vector3[] n = { new Vector3(0.2f, 1f, 0.15f).normalized, new Vector3(1f, 0.25f, -0.2f).normalized,
                        new Vector3(-0.35f, 0.35f, 1f).normalized, new Vector3(0.8f, -0.7f, 0.6f).normalized };
        var px = new Color32[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float th = (x + 0.5f) / w * Mathf.PI * 2f, ph = (y + 0.5f) / h * Mathf.PI;
                var p = new Vector3(Mathf.Sin(ph) * Mathf.Cos(th), Mathf.Cos(ph), Mathf.Sin(ph) * Mathf.Sin(th));
                float v = 0.97f;
                for (int i = 0; i < n.Length; i++)
                {
                    float d = Mathf.Abs(Vector3.Dot(p, n[i]));
                    if (d < 0.30f)
                    {
                        v = 0.80f;                                        // badan pita
                        if (d > 0.235f) v = 0.40f;                        // tepi gelap
                        else if (Mathf.Abs(d - 0.115f) < 0.018f) v = 0.62f; // garis serat di tengah pita
                    }
                }
                byte b = (byte)(Mathf.Clamp01(v) * 255f);
                px[y * w + x] = new Color32(b, b, b, 255);
            }
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.SetPixels32(px); tex.Apply();
        return tex;
    }
}
