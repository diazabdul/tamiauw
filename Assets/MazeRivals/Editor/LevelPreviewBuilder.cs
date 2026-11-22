using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Preview papan di Level Select (prototipe): (1) merekam loop 2.5D dari scene level, (2) menyusun ulang layar Level Select
// di prefab menu (preview besar + tab level + panel info). Kedua langkah aman dijalankan berulang.
[InitializeOnLoad]
public static class LevelPreviewBuilder
{
    const string PreviewRoot = "Assets/MazeRivals/Art/LevelPreviews";
    const string BootstrapperPath = "Assets/Scenes/Bootstrapper.unity";
    const string OriginalSceneKey = "MazeRivals.PreviewRecScene";
    const string RoundPath = "Assets/MazeRivals/Resources/UI/ui_round.png";

    static LevelPreviewBuilder()
    {
        EditorApplication.playModeStateChanged += OnPlayMode;
    }

    // ================================================================
    // Rekam
    // ================================================================

    [MenuItem("Tools/Maze Rivals/Level/Rekam Preview Level 3 (prototipe 2.5D)", priority = 67)]
    static void RecordLevel3() => Record("Level 3.unity");

    static void Record(string sceneFileName)
    {
        if (EditorApplication.isPlaying || EditorApplication.isCompiling) { Debug.LogWarning("Hentikan Play Mode / tunggu compile dulu."); return; }
        if (!File.Exists(BootstrapperPath)) { Debug.LogWarning("Bootstrapper scene belum ada. Jalankan Build All dulu."); return; }

        // Cari LevelData yang menunjuk scene itu.
        string assetPath = null, sceneName = null, scenePathFound = null;
        foreach (string guid in AssetDatabase.FindAssets("t:LevelData"))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var level = AssetDatabase.LoadAssetAtPath<LevelData>(path);
            if (level == null || level.hiddenInMenu || level.isTutorial) continue;
            var sceneAsset = new SerializedObject(level).FindProperty("scene")?.FindPropertyRelative("asset");
            if (sceneAsset == null || sceneAsset.objectReferenceValue == null) continue;
            string scenePath = AssetDatabase.GetAssetPath(sceneAsset.objectReferenceValue);
            if (Path.GetFileName(scenePath) != sceneFileName) continue;
            assetPath = path;
            sceneName = Path.GetFileNameWithoutExtension(scenePath);
            scenePathFound = scenePath;
            break;
        }
        if (assetPath == null) { Debug.LogWarning("Tidak ada LevelData yang menunjuk " + sceneFileName + ". Jalankan 'Daftarkan Level 1-4 ke Registry' dulu."); return; }

        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        SessionState.SetString(OriginalSceneKey, EditorSceneManager.GetActiveScene().path);

        string outDir = PreviewRoot + "/" + sceneName.Replace(' ', '_').ToLowerInvariant();
        var job = new LevelPreviewRecorder.Job { outDir = outDir, levelAsset = assetPath };

        // Baca pose kamera gameplay dari scene level (Camera.main), sebelum Play dimulai.
        EditorSceneManager.OpenScene(scenePathFound, OpenSceneMode.Single);
        Camera game = Camera.main;
        if (game != null)
        {
            job.hasCam = true;
            job.camPos = game.transform.position;
            job.camRot = game.transform.rotation;
            job.camOrtho = game.orthographic;
            job.camFov = game.fieldOfView;
            job.camOrthoSize = game.orthographicSize;
            job.camNear = game.nearClipPlane;
            job.camFar = game.farClipPlane;
            job.camClear = (int)game.clearFlags;
            job.camBg = game.backgroundColor;
            job.camMask = game.cullingMask;
        }
        else Debug.LogWarning("Camera.main tidak ditemukan di " + sceneName + "; memakai sudut bawaan.");
        SessionState.SetString(LevelPreviewRecorder.Key, JsonUtility.ToJson(job));

        // Minta Bootstrapper memuat scene level itu (sama seperti Play Current Scene).
        var request = new EditorPlayRequest.Request { sceneName = sceneName };
        SessionState.SetString(EditorPlayRequest.Key, JsonUtility.ToJson(request));

        EditorSceneManager.OpenScene(BootstrapperPath, OpenSceneMode.Single);
        EditorApplication.isPlaying = true;
        Debug.Log("Merekam preview " + sceneName + " ... jangan sentuh Unity sampai Play berhenti sendiri (sekitar 10 detik).");
    }

    static void OnPlayMode(PlayModeStateChange state)
    {
        if (state != PlayModeStateChange.EnteredEditMode) return;

        string json = SessionState.GetString(LevelPreviewRecorder.DoneKey, "");
        string original = SessionState.GetString(OriginalSceneKey, "");
        bool pending = !string.IsNullOrEmpty(original);
        if (!string.IsNullOrEmpty(json)) { SessionState.EraseString(LevelPreviewRecorder.DoneKey); Import(JsonUtility.FromJson<LevelPreviewRecorder.Job>(json)); }
        if (pending)
        {
            SessionState.EraseString(OriginalSceneKey);
            EditorApplication.delayCall += () => { if (File.Exists(original)) EditorSceneManager.OpenScene(original, OpenSceneMode.Single); };
        }
    }

    static void Import(LevelPreviewRecorder.Job job)
    {
        AssetDatabase.Refresh();
        string[] files = Directory.GetFiles(job.outDir, "frame_*.jpg");
        System.Array.Sort(files);

        AssetDatabase.StartAssetEditing();
        try
        {
            foreach (string f in files)
            {
                string path = f.Replace('\\', '/');
                var imp = AssetImporter.GetAtPath(path) as TextureImporter;
                if (imp == null) continue;
                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.mipmapEnabled = false;
                imp.maxTextureSize = 1024;
                imp.alphaIsTransparency = false;
                imp.SaveAndReimport();
            }
        }
        finally { AssetDatabase.StopAssetEditing(); }
        AssetDatabase.Refresh();

        var sprites = new List<Sprite>();
        foreach (string f in files)
        {
            var sp = AssetDatabase.LoadAssetAtPath<Sprite>(f.Replace('\\', '/'));
            if (sp != null) sprites.Add(sp);
        }

        var level = AssetDatabase.LoadAssetAtPath<LevelData>(job.levelAsset);
        if (level == null) { Debug.LogWarning("LevelData " + job.levelAsset + " tidak ditemukan."); return; }
        level.previewFrames = sprites.ToArray();
        level.previewFps = job.fps;
        EditorUtility.SetDirty(level);
        AssetDatabase.SaveAssets();
        Debug.Log("Preview direkam: " + sprites.Count + " frame di " + job.outDir + " dan dipasang ke " + level.name + ".");
    }

    // ================================================================
    // Layout prefab
    // ================================================================

    [MenuItem("Tools/Maze Rivals/Susun Level Select dengan Preview Besar", priority = 73)]
    public static void UpgradeLayout()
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
            if (ui.transform.Find("PreviewFrame") != null) { Debug.Log("Level Select sudah punya preview besar. Tidak ada yang diubah."); return; }

            var uiSo = new SerializedObject(ui);
            var card = uiSo.FindProperty("cardTemplate").objectReferenceValue as LevelCardUI;
            var row = uiSo.FindProperty("cardContainer").objectReferenceValue as RectTransform;
            var panel = ui.transform.Find("DetailPanel") as RectTransform;
            if (card == null || row == null || panel == null)
            {
                Debug.LogWarning("Jalankan 'Rapikan Level Select (Foto Papan + Panel Info)' dulu.");
                return;
            }

            var screen = (RectTransform)ui.transform;
            var round = AssetDatabase.LoadAssetAtPath<Sprite>(RoundPath);

            // --- preview besar ---
            var frame = NewRect("PreviewFrame", screen, new Vector2(1052f, 597f), new Vector2(-330f, 13f));
            var frameImg = frame.gameObject.AddComponent<Image>();
            SetRound(frameImg, round, new Color32(43, 30, 63, 255));
            frameImg.raycastTarget = false;
            frame.SetSiblingIndex(row.GetSiblingIndex());

            var clip = NewRect("Clip", frame, new Vector2(1028f, 573f), Vector2.zero);
            var clipImg = clip.gameObject.AddComponent<Image>();
            SetRound(clipImg, round, Color.white);
            clipImg.raycastTarget = false;
            clip.gameObject.AddComponent<Mask>().showMaskGraphic = false;

            var prev = NewRect("Preview", clip, new Vector2(1028f, 573f), Vector2.zero);
            var prevImg = prev.gameObject.AddComponent<Image>();
            prevImg.color = Color.white;
            prevImg.raycastTarget = false;
            prevImg.preserveAspect = false;
            prevImg.enabled = false;
            var player = prev.gameObject.AddComponent<LevelPreviewPlayer>();
            var psp = new SerializedObject(player);
            psp.FindProperty("image").objectReferenceValue = prevImg;
            psp.ApplyModifiedPropertiesWithoutUndo();

            uiSo.FindProperty("preview").objectReferenceValue = player;
            uiSo.ApplyModifiedPropertiesWithoutUndo();

            // --- panel info di kanan preview ---
            panel.sizeDelta = new Vector2(620f, 597f);
            panel.anchoredPosition = new Vector2(540f, 13f);
            Place(panel, "Name", new Vector2(580f, 80f), new Vector2(0f, 200f), 60f);
            Place(panel, "Description", new Vector2(540f, 300f), new Vector2(0f, 30f), 34f);
            Place(panel, "Stats", new Vector2(580f, 60f), new Vector2(0f, -215f), 32f);

            // --- tab level di bawah ---
            row.sizeDelta = new Vector2(1700f, 110f);
            row.anchoredPosition = new Vector2(0f, -355f);
            var layout = row.GetComponent<HorizontalLayoutGroup>();
            if (layout != null) layout.spacing = 30f;

            var crt = (RectTransform)card.transform;
            crt.sizeDelta = new Vector2(395f, 96f);
            var le = card.GetComponent<LayoutElement>();
            if (le != null) { le.preferredWidth = 395f; le.preferredHeight = 96f; }

            var cardSo = new SerializedObject(card);
            var thumb = cardSo.FindProperty("thumbnail").objectReferenceValue as Image;
            if (thumb != null)
            {
                var t = thumb.rectTransform;
                t.anchorMin = t.anchorMax = new Vector2(0.5f, 0.5f);
                t.sizeDelta = new Vector2(150f, 84f);
                t.anchoredPosition = new Vector2(-120f, 0f);
            }
            PlaceCard(cardSo, "nameText", new Vector2(230f, 44f), new Vector2(70f, 18f), 36f);
            PlaceCard(cardSo, "infoText", new Vector2(230f, 30f), new Vector2(70f, -22f), 20f);

            PrefabUtility.SaveAsPrefabAsset(root, MainMenuPrefabBuilder.PrefabPath);
            Debug.Log("Level Select disusun ulang: preview besar di kiri, panel info di kanan, tab level di bawah.");
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    static void Place(RectTransform parent, string childName, Vector2 size, Vector2 pos, float fontSize)
    {
        var t = parent.Find(childName) as RectTransform;
        if (t == null) return;
        t.sizeDelta = size;
        t.anchoredPosition = pos;
        var tmp = t.GetComponent<TMP_Text>();
        if (tmp != null) tmp.fontSize = fontSize;
    }

    static void PlaceCard(SerializedObject cardSo, string field, Vector2 size, Vector2 pos, float fontSize)
    {
        var t = cardSo.FindProperty(field).objectReferenceValue as TMP_Text;
        if (t == null) return;
        var rt = t.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = size;
        rt.anchoredPosition = pos;
        t.fontSize = fontSize;
    }

    static void SetRound(Image img, Sprite round, Color color)
    {
        img.sprite = round;
        img.type = round != null ? Image.Type.Sliced : Image.Type.Simple;
        img.color = color;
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
}
