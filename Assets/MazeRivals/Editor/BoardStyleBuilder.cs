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
        Texture2D finishTex = LoadTex("finish_mangkuk");   // gambar mangkuk makan kucing (dibuat di luar Unity)
        Texture2D kalengTex = LoadTex("kaleng_pop");        // kaleng bergelang karet pink + tutup oranye (UV mengikuti ktr_bumper_kaleng.fbx)
        Material kalengM = Mat(toon, "Kaleng_Pop", kalengTex, Color.white);

        Material boardM = Mat(toon, "Papan_Mint", mintTex, Color.white);
        Material rimM = Mat(toon, "Papan_RimKrem", null, new Color32(255, 244, 214, 255));
        Material finishM = Mat(toon, "Finish_Ikan", finishTex, Color.white);
        Texture2D sekatTex = SaveTex("pembatas_krem", MakeSekat(), TextureWrapMode.Repeat);
        Material obYellow = Mat(toon, "Obstacle_Kuning", sekatTex, Color.white);
        Material obPink = Mat(toon, "Obstacle_Pink", sekatTex, Color.white);
        obYellow.mainTextureScale = new Vector2(10f, 1f);
        obPink.mainTextureScale = new Vector2(10f, 1f);
        Texture2D padTex = SaveTex("boost_pad", MakePad(512), TextureWrapMode.Clamp);
        Material boostM = Mat(toon, "Boost_Kuning", padTex, Color.white);
        Material ringM = Mat(toon, "Lubang_Cincin", null, new Color32(255, 244, 214, 255));
        Material holeM = Mat(toon, "Lubang_Gelap", null, new Color32(38, 26, 52, 255));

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
            else if (IsUnder(r.transform, "Bumper_Gelas_")) { Set(r, kalengM); n++; }
            else if (nm == "Pembatas_1") { Set(r, obYellow); n++; }
            else if (nm == "Pembatas_2") { Set(r, obPink); n++; }
            else if (nm == "Visual" && r.transform.parent != null && r.transform.parent.name == "Zona_Finish") { Set(r, finishM); n++; }
        }
        // pad boost kuning cerah + panah oranye; lubang diberi cincin krem
        foreach (Transform t in pivot.GetComponentsInChildren<Transform>(true))
        {
            if (t == null || t.name == "Cincin_Krem") continue;
            if (t.name == "BoostPad_Talenan")
            {
                Vector3 padScale = Vector3.one;
                foreach (Renderer r in t.GetComponentsInChildren<Renderer>(true))
                {
                    if (r.name == "Visual") { Set(r, boostM); padScale = r.transform.localScale; }
                    n++;
                }
                BuildChevrons(t, padScale, toon);
            }
            else if (t.name.StartsWith("Lubang_") && t.Find("Visual") != null)
            {
                Transform v = t.Find("Visual");
                Set(v.GetComponent<Renderer>(), holeM);
                v.localPosition = new Vector3(0f, 0.02f, 0f);
                // cincin krem datar (annulus) di sekeliling lubang; bagian tengah kosong supaya lubang gelap tetap terlihat
                float rIn = v.localScale.x * 0.5f * 0.97f, rOut = v.localScale.x * 0.5f * 1.3f;
                Transform oldRing = t.Find("Cincin_Krem");
                if (oldRing != null) Object.DestroyImmediate(oldRing.gameObject);
                var rg = new GameObject("Cincin_Krem");
                rg.transform.SetParent(t, false);
                rg.transform.localPosition = new Vector3(0f, 0.07f, 0f);
                rg.AddComponent<MeshFilter>().sharedMesh = MakeRing(rIn, rOut);
                var rr = rg.AddComponent<MeshRenderer>();
                rr.sharedMaterial = ringM;
                rr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                rr.receiveShadows = false;
                n++;
            }
        }
        // bersihkan visual pagar tambahan dari percobaan sebelumnya (perbaikan sebenarnya ada di tekstur papan)
        foreach (string pn in new[] { "Pagar_Bawah", "Pagar_Atas" })
        {
            Transform pg = pivot.Find(pn);
            Transform vk = pg != null ? pg.Find("Visual_Krem") : null;
            if (vk != null) Object.DestroyImmediate(vk.gameObject);
        }
        AssetDatabase.SaveAssets();
        Debug.Log("Gaya papan Mint: " + n + " renderer diperbarui.");
    }

    // Tiga chevron ">" (menunjuk +Z lokal pad) sebagai objek terpisah; dinyalakan bergantian oleh BoostPadAnimator
    static void BuildChevrons(Transform pad, Vector3 padScale, Shader toon)
    {
        for (int i = pad.childCount - 1; i >= 0; i--)
            if (pad.GetChild(i).name.StartsWith("Chevron_")) Object.DestroyImmediate(pad.GetChild(i).gameObject);

        Material chevM = Mat(toon, "Boost_Chevron", null, new Color32(255, 140, 60, 255));
        const string meshPath = MatDir + "/Chevron_Mesh.asset";
        var old = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
        if (old != null) AssetDatabase.DeleteAsset(meshPath);
        Mesh mesh = MakeChevronMesh(Mathf.Min(0.8f, padScale.x * 0.31f), 0.7f, 0.3f);
        AssetDatabase.CreateAsset(mesh, meshPath);

        var rends = new Renderer[3];
        for (int i = 0; i < 3; i++)
        {
            var g = new GameObject("Chevron_" + (i + 1));
            g.transform.SetParent(pad, false);
            g.transform.localPosition = new Vector3(0f, 0.08f, (i - 1) * 0.85f + 0.15f);
            g.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = g.AddComponent<MeshRenderer>();
            mr.sharedMaterial = chevM;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            rends[i] = mr;
        }
        var anim = pad.GetComponent<BoostPadAnimator>();
        if (anim == null) anim = pad.gameObject.AddComponent<BoostPadAnimator>();
        anim.chevrons = rends;
        anim.halfSize = new Vector2(padScale.x * 0.5f, padScale.z * 0.5f);
        EditorUtility.SetDirty(anim);
    }

    static Mesh MakeChevronMesh(float hw, float d, float th)
    {
        var v = new Vector3[]
        {
            new Vector3(-hw, 0, -d / 2),      // A
            new Vector3(0, 0, d / 2),         // B
            new Vector3(hw, 0, -d / 2),       // C
            new Vector3(hw, 0, -d / 2 - th),  // D
            new Vector3(0, 0, d / 2 - th),    // E
            new Vector3(-hw, 0, -d / 2 - th), // F
        };
        var m = new Mesh { name = "Chevron_Mesh", vertices = v, triangles = new[] { 0, 1, 4, 0, 4, 5, 1, 2, 3, 1, 3, 4 } };
        var ns = new Vector3[v.Length]; for (int i = 0; i < ns.Length; i++) ns[i] = Vector3.up;
        m.normals = ns;
        var uv = new Vector2[v.Length]; m.uv = uv;
        m.RecalculateBounds();
        return m;
    }

    static bool IsUnder(Transform t, string prefix)
    {
        for (; t != null; t = t.parent) if (t.name.StartsWith(prefix)) return true;
        return false;
    }

    static Texture2D LoadTex(string name)
    {
        string path = TexDir + "/" + name + ".png";
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        var imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp != null && (imp.wrapMode != TextureWrapMode.Clamp || !imp.mipmapEnabled))
        {
            imp.wrapMode = TextureWrapMode.Clamp; imp.filterMode = FilterMode.Bilinear; imp.mipmapEnabled = true;
            imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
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
    // Tata letak UV mengikuti ktr_board_talenan.fbx: permukaan atas (papan) = u 0..1, v 0.283..0.997 (baris gambar 3..733 dari atas),
    // v kecil = sisi z+ (dekat kamera). Bevel dan sisi papan ada di v 0..0.25 (baris 768 ke bawah).
    static Texture2D MakeMint(int n)
    {
        float k = n / 1024f;
        int top0 = Mathf.RoundToInt(3 * k), top1 = Mathf.RoundToInt(733 * k);   // baris gambar (dari atas)
        int band = Mathf.RoundToInt(30 * k), line = Mathf.Max(3, Mathf.RoundToInt(5 * k));
        int step = Mathf.RoundToInt(64 * k);
        float dotR = 9.5f * k;
        Color32 creamDark = new Color32(238, 222, 184, 255);
        var px = new Color32[n * n];
        for (int yi = 0; yi < n; yi++)
            for (int x = 0; x < n; x++)
            {
                Color32 c;
                if (yi >= top0 && yi <= top1)
                {
                    int ex = Mathf.Min(x, n - 1 - x);
                    int ey = Mathf.Min(yi - top0, top1 - yi);
                    int e = Mathf.Min(ex, ey);
                    if (e < line) c = Ink;
                    else if (e < band) c = Cream;
                    else if (e < band + line) c = Ink;
                    else
                    {
                        c = Mint;
                        int ly = yi - top0;
                        int row = ly / step;
                        float ox = (row % 2 == 0) ? 0 : step * 0.5f;
                        float cx = Mathf.Floor((x - ox) / step) * step + ox + step * 0.5f;
                        float cy = row * step + step * 0.5f;
                        float dx = x - cx, dy = ly - cy;
                        if (dx * dx + dy * dy < dotR * dotR) c = MintDot;
                    }
                }
                else if (yi < top0) c = Cream;
                else if (yi >= Mathf.RoundToInt(768 * k) && yi <= Mathf.RoundToInt(850 * k)) c = Cream;   // bevel
                else c = creamDark;                                                                         // sisi dan bawah
                px[(n - 1 - yi) * n + x] = c;
            }
        var t = new Texture2D(n, n, TextureFormat.RGBA32, false);
        t.SetPixels32(px); t.Apply();
        return t;
    }

    // Pad boost: kuning cerah dengan bingkai krem; chevron dibuat sebagai objek beranimasi (BoostPadAnimator)
    static Texture2D MakePad(int n)
    {
        var px = new Color32[n * n];
        Color32 yellow = new Color32(255, 214, 70, 255);
        int e0 = n / 40, e1 = n / 12;
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                int e = Mathf.Min(Mathf.Min(x, n - 1 - x), Mathf.Min(y, n - 1 - y));
                Color32 c = yellow;
                if (e < e0) c = Ink;
                else if (e < e1) c = Cream;
                else if (e < e1 + e0) c = Ink;
                px[y * n + x] = c;
            }
        var t = new Texture2D(n, n, TextureFormat.RGBA32, false);
        t.SetPixels32(px); t.Apply();
        return t;
    }

    // Sekat krem selaras dengan pagar: krem, garis pink di tengah, dash mint di atas dan bawah garis
    static Texture2D MakeSekat()
    {
        int n = 128;
        var px = new Color32[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                Color32 c = Cream;
                if (y > n * 0.40f && y < n * 0.60f) c = Pink;
                else if ((y > n * 0.15f && y < n * 0.28f) || (y > n * 0.72f && y < n * 0.85f))
                    if (x > n * 0.2f && x < n * 0.8f) c = MintDot;
                px[y * n + x] = c;
            }
        var t = new Texture2D(n, n, TextureFormat.RGBA32, false);
        t.SetPixels32(px); t.Apply();
        return t;
    }

    // Garis diagonal ala permen; diulang (tiling) sepanjang pembatas
    static Texture2D MakeStripe(Color32 a, Color32 b)
    {
        int n = 128;
        var px = new Color32[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
                px[y * n + x] = ((x + y) % n) < n / 2 ? a : b;
        var t = new Texture2D(n, n, TextureFormat.RGBA32, false);
        t.SetPixels32(px); t.Apply();
        return t;
    }

    static Mesh MakeRing(float rIn, float rOut)
    {
        const int seg = 40;
        var vs = new Vector3[seg * 2]; var uv = new Vector2[seg * 2]; var tri = new int[seg * 6];
        for (int i = 0; i < seg; i++)
        {
            float a = i * Mathf.PI * 2f / seg;
            vs[i] = new Vector3(Mathf.Cos(a) * rIn, 0f, Mathf.Sin(a) * rIn);
            vs[seg + i] = new Vector3(Mathf.Cos(a) * rOut, 0f, Mathf.Sin(a) * rOut);
            uv[i] = uv[seg + i] = new Vector2(0.5f, 0.5f);
            int j = (i + 1) % seg;
            int k = i * 6;
            tri[k] = i; tri[k + 1] = seg + j; tri[k + 2] = seg + i;
            tri[k + 3] = i; tri[k + 4] = j; tri[k + 5] = seg + j;
        }
        var m = new Mesh { name = "RingKrem", vertices = vs, uv = uv, triangles = tri };
        m.RecalculateNormals(); m.RecalculateBounds();
        // normal menghadap atas
        var ns = new Vector3[vs.Length]; for (int i = 0; i < ns.Length; i++) ns[i] = Vector3.up; m.normals = ns;
        return m;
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
