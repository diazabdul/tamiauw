using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

// Menambahkan animasi background ke MainMenu_Canvas.prefab yang SUDAH ada: kotak-kotak yang bergeser, kaki kucing
// yang melayang (objek terpisah), dan animasi masuk di layar Home. Tekstur dibuat sekali lewat kode lalu disimpan
// sebagai PNG di Assets/MazeRivals/Art/MenuFX. Aman dijalankan berulang: bagian yang sudah ada dilewati.
public static class MenuBackdropBuilder
{
    const string Dir = "Assets/MazeRivals/Art/MenuFX";
    const string GradientPath = Dir + "/menu_bg_gradient.png";
    const string CheckerPath = Dir + "/menu_bg_checker.png";
    const string PawPath = Dir + "/menu_paw.png";
    const string PinkPath = Dir + "/menu_bg_gradient_pink.png";

    const int PawCount = 10;

    [MenuItem("Tools/Maze Rivals/Tambah Animasi Background ke Main Menu Prefab", priority = 68)]
    public static void Upgrade()
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(MainMenuPrefabBuilder.PrefabPath) == null)
        {
            Debug.LogWarning("MainMenu_Canvas.prefab belum ada. Jalankan builder menu dulu.");
            return;
        }

        var gradient = EnsureTexture(GradientPath, MakeGradient, true, false);
        var checker = EnsureTexture(CheckerPath, MakeChecker, false, true);
        var paw = EnsureTexture(PawPath, MakePaw, true, false);
        EnsureTexture(PinkPath, MakeGradientPink, true, false);

        GameObject root = PrefabUtility.LoadPrefabContents(MainMenuPrefabBuilder.PrefabPath);
        try
        {
            bool changed = false;
            Transform bg = root.transform.Find("Background");

            if (root.transform.Find("Checker") == null)
            {
                if (bg != null)
                {
                    var img = bg.GetComponent<Image>();
                    img.sprite = gradient != null ? AssetDatabase.LoadAssetAtPath<Sprite>(GradientPath) : img.sprite;
                    img.type = Image.Type.Simple;
                    img.color = Color.white;
                }
                var rt = NewStretched("Checker", root.transform);
                rt.SetSiblingIndex(bg != null ? bg.GetSiblingIndex() + 1 : 0);
                var raw = rt.gameObject.AddComponent<RawImage>();
                raw.texture = checker;
                raw.uvRect = new Rect(0f, 0f, 1920f / 256f, 1080f / 256f);
                raw.raycastTarget = false;
                rt.gameObject.AddComponent<MenuBackdropFX>();
                changed = true;
            }

            if (root.transform.Find("Paws") == null)
            {
                var layer = NewStretched("Paws", root.transform);
                layer.SetSiblingIndex(root.transform.Find("Checker").GetSiblingIndex() + 1);
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(PawPath);
                for (int i = 0; i < PawCount; i++)
                {
                    var go = new GameObject("Paw_" + (i + 1), typeof(RectTransform));
                    go.transform.SetParent(layer, false);
                    var rt = (RectTransform)go.transform;
                    rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
                    rt.sizeDelta = new Vector2(90f, 90f);
                    var img = go.AddComponent<Image>();
                    img.sprite = sprite;
                    img.color = new Color(1f, 1f, 1f, 0.3f);
                    img.raycastTarget = false;
                    go.AddComponent<FloatingPaw>();
                }
                changed = true;
            }

            if (root.transform.Find("Gradient_Pink") == null)
            {
                var rt = NewStretched("Gradient_Pink", root.transform);
                Transform b = root.transform.Find("Background");
                rt.SetSiblingIndex(b != null ? b.GetSiblingIndex() + 1 : 0);
                var img = rt.gameObject.AddComponent<Image>();
                img.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(PinkPath);
                img.type = Image.Type.Simple;
                img.color = new Color(1f, 1f, 1f, 0f);
                img.raycastTarget = false;
                rt.gameObject.AddComponent<MenuColorBreath>();
                changed = true;
            }

            if (root.transform.Find("PeekingCat") == null)
            {
                var go = new GameObject("PeekingCat", typeof(RectTransform));
                go.transform.SetParent(root.transform, false);
                Transform paws = root.transform.Find("Paws");
                go.transform.SetSiblingIndex(paws != null ? paws.GetSiblingIndex() + 1 : 1);
                var rt = (RectTransform)go.transform;
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = new Vector2(380f, 380f);
                var img = go.AddComponent<Image>();
                img.raycastTarget = false;
                img.preserveAspect = true;
                img.enabled = false;
                var peek = go.AddComponent<PeekingCat>();

                var guids = AssetDatabase.FindAssets("t:CatDefinition");
                var so = new SerializedObject(peek);
                var arr = so.FindProperty("cats");
                arr.arraySize = guids.Length;
                for (int i = 0; i < guids.Length; i++)
                    arr.GetArrayElementAtIndex(i).objectReferenceValue = AssetDatabase.LoadAssetAtPath<CatDefinition>(AssetDatabase.GUIDToAssetPath(guids[i]));
                so.ApplyModifiedPropertiesWithoutUndo();
                changed = true;
            }

            var home = root.GetComponentInChildren<HomeScreenUI>(true);
            if (home != null && home.GetComponent<MenuIntro>() == null)
            {
                var intro = home.gameObject.AddComponent<MenuIntro>();
                var so = new SerializedObject(intro);
                so.FindProperty("title").objectReferenceValue = home.transform.Find("Title");
                so.FindProperty("buttonsRoot").objectReferenceValue = home.transform.Find("Buttons");
                so.ApplyModifiedPropertiesWithoutUndo();
                changed = true;
            }

            if (changed)
            {
                PrefabUtility.SaveAsPrefabAsset(root, MainMenuPrefabBuilder.PrefabPath);
                Debug.Log("Prefab menu diperbarui: animasi background (kotak bergeser, kaki melayang) dan animasi masuk Home ditambahkan.");
            }
            else Debug.Log("Prefab menu sudah punya animasi background. Tidak ada yang diubah.");
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    static RectTransform NewStretched(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        return rt;
    }

    // ---------- tekstur ----------

    delegate Texture2D Maker();

    static Texture2D EnsureTexture(string path, Maker make, bool asSprite, bool repeat)
    {
        var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (existing != null) return existing;

        if (!AssetDatabase.IsValidFolder("Assets/MazeRivals/Art")) AssetDatabase.CreateFolder("Assets/MazeRivals", "Art");
        if (!AssetDatabase.IsValidFolder(Dir)) AssetDatabase.CreateFolder("Assets/MazeRivals/Art", "MenuFX");

        var tex = make();
        System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);

        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        imp.textureType = asSprite ? TextureImporterType.Sprite : TextureImporterType.Default;
        if (asSprite) imp.spriteImportMode = SpriteImportMode.Single;
        imp.mipmapEnabled = false;
        imp.alphaIsTransparency = true;
        imp.wrapMode = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
        imp.filterMode = FilterMode.Bilinear;
        imp.npotScale = TextureImporterNPOTScale.None;
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    // Gradasi vertikal oranye ke salmon (warna sel gelap di background lama).
    static Texture2D MakeGradient()
    {
        const int W = 4, H = 256;
        var tex = new Texture2D(W, H, TextureFormat.RGBA32, false);
        Color top = new Color32(255, 200, 112, 255), bottom = new Color32(255, 142, 110, 255);
        for (int y = 0; y < H; y++)
        {
            Color c = Color.Lerp(bottom, top, y / (H - 1f)); // y=0 adalah bawah
            for (int x = 0; x < W; x++) tex.SetPixel(x, y, c);
        }
        tex.Apply();
        return tex;
    }

    // Gradasi pink yang dipadukan perlahan di atas gradasi oranye.
    static Texture2D MakeGradientPink()
    {
        const int W = 4, H = 256;
        var tex = new Texture2D(W, H, TextureFormat.RGBA32, false);
        Color top = new Color32(255, 150, 160, 255), bottom = new Color32(255, 96, 150, 255);
        for (int y = 0; y < H; y++)
        {
            Color c = Color.Lerp(bottom, top, y / (H - 1f));
            for (int x = 0; x < W; x++) tex.SetPixel(x, y, c);
        }
        tex.Apply();
        return tex;
    }

    // Ubin 2x2 sel (tiap sel 128 px): sel terang = putih transparan ~10%, sel gelap = kosong.
    static Texture2D MakeChecker()
    {
        const int S = 256, Cell = 128;
        var tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
        var light = new Color(1f, 1f, 1f, 0.095f);
        var clear = new Color(1f, 1f, 1f, 0f);
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
                tex.SetPixel(x, y, ((x / Cell) + (y / Cell)) % 2 == 0 ? light : clear);
        tex.Apply();
        return tex;
    }

    // Telapak kaki kucing: satu bantalan besar dan empat jari, putih dengan tepi halus.
    static Texture2D MakePaw()
    {
        const int S = 256, SS = 3;
        var tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                int hit = 0;
                for (int sy = 0; sy < SS; sy++)
                    for (int sx = 0; sx < SS; sx++)
                    {
                        float u = (x + (sx + 0.5f) / SS) / S;
                        float v = 1f - (y + (sy + 0.5f) / SS) / S; // v ke atas
                        if (InPaw(u, v)) hit++;
                    }
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, hit / (float)(SS * SS)));
            }
        tex.Apply();
        return tex;
    }

    static bool InPaw(float u, float v)
    {
        return Ellipse(u, v, 0.50f, 0.34f, 0.27f, 0.21f, 0f)
            || Ellipse(u, v, 0.16f, 0.60f, 0.095f, 0.135f, 25f)
            || Ellipse(u, v, 0.37f, 0.80f, 0.100f, 0.140f, 8f)
            || Ellipse(u, v, 0.63f, 0.80f, 0.100f, 0.140f, -8f)
            || Ellipse(u, v, 0.84f, 0.60f, 0.095f, 0.135f, -25f);
    }

    static bool Ellipse(float u, float v, float cx, float cy, float rx, float ry, float deg)
    {
        float a = deg * Mathf.Deg2Rad, ca = Mathf.Cos(a), sa = Mathf.Sin(a);
        float dx = u - cx, dy = v - cy;
        float px = dx * ca + dy * sa, py = -dx * sa + dy * ca;
        return (px * px) / (rx * rx) + (py * py) / (ry * ry) <= 1f;
    }
}
