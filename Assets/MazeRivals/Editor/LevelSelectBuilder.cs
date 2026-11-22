using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Level Select: (1) menambah foto papan + panel info ke MainMenu_Canvas.prefab yang SUDAH ada (aman dijalankan
// berulang), dan (2) memotret papan tiap level dari atas sebagai thumbnail dan mengisinya ke LevelData.
public static class LevelSelectBuilder
{
    const string ThumbDir = "Assets/MazeRivals/Art/LevelThumbs";
    const string RoundPath = "Assets/MazeRivals/Resources/UI/ui_round.png";
    const int ThumbW = 960, ThumbH = 540;

    // ================================================================
    // Prefab
    // ================================================================

    [MenuItem("Tools/Maze Rivals/Rapikan Level Select (Foto Papan + Panel Info)", priority = 72)]
    public static void UpgradePrefab()
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(MainMenuPrefabBuilder.PrefabPath) == null)
        {
            Debug.LogWarning("MainMenu_Canvas.prefab belum ada. Jalankan builder menu dulu.");
            return;
        }

        GameObject root = PrefabUtility.LoadPrefabContents(MainMenuPrefabBuilder.PrefabPath);
        try
        {
            var ui = root.GetComponentInChildren<LevelSelectUI>(true);
            if (ui == null) { Debug.LogWarning("LevelSelectUI tidak ditemukan di prefab."); return; }
            var uiSo = new SerializedObject(ui);
            var card = uiSo.FindProperty("cardTemplate").objectReferenceValue as LevelCardUI;
            if (card == null) { Debug.LogWarning("Kartu contoh Level Select tidak ditemukan."); return; }

            bool changed = false;
            var cardSo = new SerializedObject(card);

            // --- kartu ---
            if (cardSo.FindProperty("photo").objectReferenceValue == null)
            {
                var rt = (RectTransform)card.transform;
                rt.sizeDelta = new Vector2(380f, 380f);
                var le = card.GetComponent<LayoutElement>();
                if (le != null) le.preferredWidth = 380f;

                var thumb = cardSo.FindProperty("thumbnail").objectReferenceValue as Image;
                if (thumb != null)
                {
                    var trt = thumb.rectTransform;
                    trt.anchorMin = trt.anchorMax = new Vector2(0.5f, 1f);
                    trt.sizeDelta = new Vector2(340f, 191f);
                    trt.anchoredPosition = new Vector2(0f, -125f);
                    thumb.color = Color.white;
                    if (thumb.GetComponent<Mask>() == null) thumb.gameObject.AddComponent<Mask>().showMaskGraphic = true;

                    var photoGo = new GameObject("Photo", typeof(RectTransform));
                    photoGo.transform.SetParent(thumb.transform, false);
                    var prt = (RectTransform)photoGo.transform;
                    prt.anchorMin = Vector2.zero; prt.anchorMax = Vector2.one;
                    prt.offsetMin = prt.offsetMax = Vector2.zero;
                    var photo = photoGo.AddComponent<Image>();
                    photo.raycastTarget = false;
                    photo.preserveAspect = false;
                    photo.enabled = false;
                    cardSo.FindProperty("photo").objectReferenceValue = photo;
                }

                SetY(cardSo, "nameText", 112f);
                SetY(cardSo, "infoText", 62f);

                var group = card.GetComponent<CanvasGroup>();
                if (group == null) group = card.gameObject.AddComponent<CanvasGroup>();
                cardSo.FindProperty("group").objectReferenceValue = group;
                cardSo.ApplyModifiedPropertiesWithoutUndo();

                // baris kartu naik sedikit supaya panel info muat di bawahnya
                var row = uiSo.FindProperty("cardContainer").objectReferenceValue as RectTransform;
                if (row != null)
                {
                    row.sizeDelta = new Vector2(row.sizeDelta.x, 420f);
                    row.anchoredPosition = new Vector2(row.anchoredPosition.x, 40f);
                }
                changed = true;
            }

            // --- panel info ---
            if (uiSo.FindProperty("detailName").objectReferenceValue == null)
            {
                var screen = (RectTransform)ui.transform;
                var round = AssetDatabase.LoadAssetAtPath<Sprite>(RoundPath);
                var panel = NewRect("DetailPanel", screen, new Vector2(1500f, 190f), new Vector2(0f, -290f));
                var bg = panel.gameObject.AddComponent<Image>();
                bg.sprite = round;
                bg.type = round != null ? Image.Type.Sliced : Image.Type.Simple;
                bg.color = new Color32(255, 246, 229, 255);
                bg.raycastTarget = false;

                var name = NewText("Name", panel, "Level 1", 50, new Vector2(1400f, 64f), new Vector2(0f, 56f), true);
                name.color = new Color32(255, 90, 138, 255);
                var desc = NewText("Description", panel, "", 30, new Vector2(1380f, 60f), new Vector2(0f, -2f), false);
                var stats = NewText("Stats", panel, "", 28, new Vector2(1400f, 40f), new Vector2(0f, -58f), false);
                stats.color = new Color32(111, 95, 134, 255);

                uiSo.FindProperty("detailName").objectReferenceValue = name;
                uiSo.FindProperty("detailDescription").objectReferenceValue = desc;
                uiSo.FindProperty("detailStats").objectReferenceValue = stats;
                uiSo.ApplyModifiedPropertiesWithoutUndo();
                changed = true;
            }

            if (changed)
            {
                PrefabUtility.SaveAsPrefabAsset(root, MainMenuPrefabBuilder.PrefabPath);
                Debug.Log("Prefab menu diperbarui: kartu level dengan foto papan dan panel info ditambahkan.");
            }
            else Debug.Log("Level Select sudah rapi. Tidak ada yang diubah.");
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    static void SetY(SerializedObject so, string field, float y)
    {
        var t = so.FindProperty(field).objectReferenceValue as TMP_Text;
        if (t != null) t.rectTransform.anchoredPosition = new Vector2(0f, y);
    }

    static RectTransform NewRect(string name, Transform parent, Vector2 size, Vector2 pos)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = size;
        rt.anchoredPosition = pos;
        return rt;
    }

    static TMP_Text NewText(string name, Transform parent, string text, float size, Vector2 box, Vector2 pos, bool display)
    {
        var rt = NewRect(name, parent, box, pos);
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        t.text = text;
        t.fontSize = size;
        t.alignment = TextAlignmentOptions.Center;
        t.color = new Color32(43, 30, 63, 255);
        t.raycastTarget = false;
        t.enableWordWrapping = true;
        if (display) UIFonts.ApplyDisplay(t); else { UIFonts.ApplyBody(t); t.fontStyle = FontStyles.Bold; }
        return t;
    }

    // ================================================================
    // Thumbnail
    // ================================================================

    [MenuItem("Tools/Maze Rivals/Level/Ambil Thumbnail Level (foto papan dari atas)", priority = 66)]
    public static void CaptureThumbnails()
    {
        if (EditorApplication.isPlaying || EditorApplication.isCompiling) { LevelBuilderUtil.Log("Batal: Unity sedang Play atau compile."); return; }
        if (LevelBuilderUtil.AnySceneDirty()) { Debug.LogWarning("Ada scene yang belum disimpan. Simpan dulu (Ctrl+S) lalu jalankan lagi."); return; }

        string original = EditorSceneManager.GetActiveScene().path;
        if (!AssetDatabase.IsValidFolder("Assets/MazeRivals/Art")) AssetDatabase.CreateFolder("Assets/MazeRivals", "Art");
        if (!AssetDatabase.IsValidFolder(ThumbDir)) AssetDatabase.CreateFolder("Assets/MazeRivals/Art", "LevelThumbs");

        int done = 0;
        try
        {
            foreach (string guid in AssetDatabase.FindAssets("t:LevelData"))
            {
                string assetPath = AssetDatabase.GUIDToAssetPath(guid);
                var level = AssetDatabase.LoadAssetAtPath<LevelData>(assetPath);
                if (level == null || level.hiddenInMenu || level.isTutorial) continue;

                // Scene diambil dari referensi di LevelData (bukan dari nama level), supaya benar walau nama salah/kembar.
                string scenePath = "";
                var sceneProp = new SerializedObject(level).FindProperty("scene");
                var sceneAsset = sceneProp != null ? sceneProp.FindPropertyRelative("asset") : null;
                if (sceneAsset != null && sceneAsset.objectReferenceValue != null) scenePath = AssetDatabase.GetAssetPath(sceneAsset.objectReferenceValue);
                if (string.IsNullOrEmpty(scenePath)) scenePath = LevelBuilderUtil.Folder + "/" + level.levelName + ".unity";
                if (AssetDatabase.LoadAssetAtPath<SceneAsset>(scenePath) == null) { Debug.LogWarning("Lewati " + level.name + ": scene " + scenePath + " tidak ada."); continue; }

                string assetName = level.name;   // disimpan sekarang: objek level bisa dilepas Unity saat scene dibuka
                EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
                string png = ThumbDir + "/thumb_" + assetName.Replace(' ', '_').ToLowerInvariant() + ".png";
                if (!Shoot(png)) { Debug.LogWarning("Lewati " + assetName + ": papan (MejaPivot) tidak ditemukan."); continue; }

                AssetDatabase.ImportAsset(png, ImportAssetOptions.ForceUpdate);
                var imp = (TextureImporter)AssetImporter.GetAtPath(png);
                if (imp != null)
                {
                    imp.textureType = TextureImporterType.Sprite;
                    imp.spriteImportMode = SpriteImportMode.Single;
                    imp.mipmapEnabled = false;
                    imp.alphaIsTransparency = false;
                    imp.SaveAndReimport();
                }
                // Membuka scene bisa melepas asset dari memori, jadi muat ulang LevelData sebelum mengisinya.
                level = AssetDatabase.LoadAssetAtPath<LevelData>(assetPath);
                if (level == null) { Debug.LogWarning("LevelData " + assetPath + " tidak bisa dimuat ulang."); continue; }
                level.thumbnail = AssetDatabase.LoadAssetAtPath<Sprite>(png);
                EditorUtility.SetDirty(level);
                done++;
            }
        }
        finally
        {
            AssetDatabase.SaveAssets();
            if (!string.IsNullOrEmpty(original)) EditorSceneManager.OpenScene(original, OpenSceneMode.Single);
        }
        Debug.Log("Thumbnail level diambil: " + done + " level. Gambar di " + ThumbDir);
    }

    // Foto papan dari atas, searah sumbu atas MejaPivot. Kamera sementara, tidak disimpan ke scene.
    static bool Shoot(string pngPath)
    {
        var pivotGo = GameObject.Find("MejaPivot");
        if (pivotGo == null) return false;
        Transform pivot = pivotGo.transform;

        bool any = false;
        Bounds local = new Bounds();
        foreach (var r in pivot.GetComponentsInChildren<Renderer>())
        {
            if (!r.enabled || r is ParticleSystemRenderer || r is TrailRenderer) continue;
            Bounds b = r.bounds;
            for (int i = 0; i < 8; i++)
            {
                Vector3 c = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                Vector3 p = pivot.InverseTransformPoint(c);
                if (!any) { local = new Bounds(p, Vector3.zero); any = true; } else local.Encapsulate(p);
            }
        }
        if (!any) return false;

        var camGo = new GameObject("ThumbCam");
        try
        {
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color32(255, 230, 194, 255);
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 200f;
            cam.allowHDR = false;
            cam.allowMSAA = false;

            Vector3 up = pivot.up;
            Vector3 center = pivot.TransformPoint(local.center);
            camGo.transform.position = center + up * 60f;
            camGo.transform.rotation = Quaternion.LookRotation(-up, pivot.forward);

            // lebar kamera mengikuti sumbu X pivot, tinggi mengikuti sumbu Z pivot, plus sedikit bingkai
            float halfW = local.extents.x * 1.08f, halfH = local.extents.z * 1.08f;
            float aspect = (float)ThumbW / ThumbH;
            cam.orthographicSize = Mathf.Max(halfH, halfW / aspect);
            cam.aspect = aspect;

            var rt = new RenderTexture(ThumbW, ThumbH, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(ThumbW, ThumbH, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, ThumbW, ThumbH), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            cam.targetTexture = null;
            File.WriteAllBytes(pngPath, tex.EncodeToPNG());
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);
        }
        finally { Object.DestroyImmediate(camGo); }
        return true;
    }
}
