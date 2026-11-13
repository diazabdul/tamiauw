using MoreMountains.Feedbacks;
using MoreMountains.Tools;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

// Membuat scene "Juice Ladder" 3D di Assets/KnowledgeSharing/KS_JuiceLadder.unity
// memakai model Maze Rivals (Meja_Kayu, Taplak, Pagar, Mangkuk_Ikan, Bola_Miauw, Miauw).
// Tidak menyentuh scene atau prefab game. Aman dijalankan ulang: scene lama ditimpa.
public static class KSJuiceLadderBuilder
{
    const string ScenePath = "Assets/KnowledgeSharing/KS_JuiceLadder.unity";
    const string GlassPath = "Assets/KnowledgeSharing/KS_BolaKaca.mat";
    const string ConfettiMatPath = "Assets/KnowledgeSharing/KS_Confetti.mat";
    const string UI = "Assets/2D/tamiauw-ui-png-v1/1x/";
    const string MeshDir = "Assets/Mesh/";

    const float TableY = 6f;
    const float BallScale = 1.25f;

    static readonly Color Ink = new Color32(0x2B, 0x1E, 0x3F, 0xFF);
    static readonly Color Green = new Color32(0x8B, 0xCB, 0x3A, 0xFF);

    static readonly string[] ChipTexts =
        { "Polos", "+ Easing", "+ Squash & Stretch", "+ UI Juice", "+ Shake & Freeze", "+ Flash, Confetti, Suara" };
    static readonly float[] ChipWidths = { 150, 190, 340, 220, 310, 430 };

    [MenuItem("Tools/Knowledge Sharing/Build Juice Ladder (3D)", priority = 201)]
    public static void Build()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        System.IO.Directory.CreateDirectory("Assets/KnowledgeSharing");

        // ---------------- Lingkungan ----------------
        var lightGo = new GameObject("Directional Light");
        var light = lightGo.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.1f;
        light.shadows = LightShadows.Soft;
        lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

        var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
        floor.name = "Lantai";
        floor.transform.localScale = new Vector3(8f, 1f, 6f);
        var floorMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/MazeRivals/Materials/LantaiMat.mat");
        if (floorMat != null) floor.GetComponent<Renderer>().sharedMaterial = floorMat;

        new GameObject("MMTimeManager").AddComponent<MMTimeManager>();

        // ---------------- Meja ----------------
        var mejaRoot = new GameObject("MejaPivot").transform;
        mejaRoot.position = new Vector3(0f, TableY, 0f);
        GameObject meja = Spawn("Meja_Kayu", mejaRoot);
        Spawn("Taplak", mejaRoot);
        Spawn("Pagar_Level1", mejaRoot);

        Vector3 finishLocal = new Vector3(-11.08f, 0f, 0f);
        Transform titikFinish = meja != null ? FindDeep(meja.transform, "Titik_Finish") : null;
        if (titikFinish != null) finishLocal = mejaRoot.InverseTransformPoint(titikFinish.position);
        finishLocal.y = 0f;
        Vector3 finishWorld = mejaRoot.TransformPoint(finishLocal);
        float side = -Mathf.Sign(finishWorld.x == 0f ? -1f : finishWorld.x); // arah dari finish ke tengah meja

        GameObject bowlGo = Spawn("Mangkuk_Ikan", mejaRoot);
        Transform bowl = null, fish = null;
        if (bowlGo != null)
        {
            bowl = bowlGo.transform;
            bowl.localPosition = finishLocal;
            bowl.localScale = Vector3.one * 1.3f;
            fish = FindDeep(bowl, "Ikan");
        }

        // ---------------- Bola + Miauw ----------------
        float y = TableY + 0.5f * BallScale;
        Vector3 startPos = new Vector3(finishWorld.x + side * 9.5f, y, -3f);
        Vector3 endPos = new Vector3(finishWorld.x + side * 1.7f, y, -1.1f);

        GameObject ballGo = Spawn("Bola_Miauw", null);
        if (ballGo == null) ballGo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        ballGo.name = "Bola_Miauw";
        ballGo.transform.position = startPos;
        ballGo.transform.localScale = Vector3.one * BallScale;
        MakeGlassTransparent(ballGo);

        GameObject miauwGo = Spawn("Miauw", null);
        GameObject eyesNormal = null, eyesHappy = null;
        if (miauwGo != null)
        {
            miauwGo.transform.position = startPos;
            miauwGo.transform.rotation = Quaternion.Euler(0f, side > 0f ? -90f : 90f, 0f);
            miauwGo.transform.localScale = Vector3.one * BallScale;
            eyesNormal = FindDeep(miauwGo.transform, "Mata_Normal")?.gameObject;
            eyesHappy = FindDeep(miauwGo.transform, "Mata_Senang")?.gameObject;
            var panic = FindDeep(miauwGo.transform, "Mata_Panik");
            if (panic != null) panic.gameObject.SetActive(false);
        }

        // ---------------- Kamera ----------------
        Vector3 center = Vector3.Lerp(startPos, endPos, 0.55f);
        center.y = TableY + 0.3f;
        center.z = -0.8f;
        var rig = new GameObject("CameraRig").transform;
        rig.position = center + new Vector3(0f, 6.5f, 10.5f);
        rig.LookAt(center);
        var shaker = rig.gameObject.AddComponent<MMPositionShaker>();
        shaker.Mode = MMPositionShaker.Modes.Transform;
        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        camGo.transform.SetParent(rig, false);
        var cam = camGo.AddComponent<Camera>();
        cam.fieldOfView = 38f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color32(0xFF, 0xD9, 0xA8, 0xFF);
        camGo.AddComponent<AudioListener>();

        // ---------------- Confetti ----------------
        ParticleSystem confetti = MakeConfetti(finishWorld + Vector3.up * 1.2f);

        // ---------------- UI ----------------
        var canvasGo = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        Transform canvas = canvasGo.transform;

        Image badge = Img(canvas, "StageBadge", Spr("ui_badge"), Color.white);
        Anchor(badge.rectTransform, new Vector2(0, 1), new Vector2(64, -56), new Vector2(900, 92));
        TMP_Text stageLabel = Text(badge.rectTransform, "StageText", "TAHAP 1 · POLOS", 46, Ink, true);
        Stretch(stageLabel.rectTransform);

        Image scorePanel = Img(canvas, "ScorePanel", Spr("ui_panel_hud"), Color.white);
        Anchor(scorePanel.rectTransform, new Vector2(1, 1), new Vector2(-64, -48), new Vector2(340, 150));
        scorePanel.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        scorePanel.rectTransform.anchoredPosition = new Vector2(-64 - 170, -48 - 75);
        TMP_Text scoreCap = Text(scorePanel.rectTransform, "SkorLabel", "SKOR", 30, Ink, false);
        Center(scoreCap.rectTransform, 300, 40, 0, 36);
        TMP_Text scoreText = Text(scorePanel.rectTransform, "SkorText", "0", 76, Ink, true);
        Center(scoreText.rectTransform, 300, 90, 0, -18);

        Image banner = Img(canvas, "FinishBanner", Spr("ui_banner"), Green);
        Center(banner.rectTransform, 780, 150, 0, 260);
        var bannerGroup = banner.gameObject.AddComponent<CanvasGroup>();
        TMP_Text bannerText = Text(banner.rectTransform, "BannerText", "FINISH!", 96, Color.white, true);
        Stretch(bannerText.rectTransform);
        banner.gameObject.SetActive(false);

        // Deretan chip tahap di bawah layar
        var chips = new Image[6];
        var chipLabels = new TMP_Text[6];
        float total = 16f * 5;
        foreach (float w in ChipWidths) total += w;
        float x = -total / 2f;
        for (int i = 0; i < 6; i++)
        {
            Image chip = Img(canvas, "Chip" + (i + 1), Spr("ui_badge"), Color.white);
            var rt = chip.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(ChipWidths[i], 72);
            rt.anchoredPosition = new Vector2(x + ChipWidths[i] / 2f, 84);
            x += ChipWidths[i] + 16f;
            TMP_Text t = Text(rt, "Text", ChipTexts[i], 30, Ink, false);
            t.fontStyle = FontStyles.Bold;
            Stretch(t.rectTransform);
            chips[i] = chip;
            chipLabels[i] = t;
        }

        Image flash = Img(canvas, "Flash", null, new Color(1, 1, 1, 0));
        Stretch(flash.rectTransform);

        // ---------------- Feel ----------------
        Transform fbRoot = new GameObject("Feedbacks").transform;

        MMF_Player shakeFreeze = Player(fbRoot, "Feel_Tahap5_ShakeFreeze");
        AddShake(shakeFreeze, shaker, 0.4f, 0.35f, "Camera shake");
        AddFreeze(shakeFreeze, 0.1f);

        MMF_Player full = Player(fbRoot, "Feel_Tahap6_FullImpact");
        AddShake(full, shaker, 0.45f, 0.4f, "Camera shake");
        AddFreeze(full, 0.1f);
        AddFlash(full, flash, Color.white, 0.65f, 0.35f, "Flash putih");
        var parts = (MMF_Particles)full.AddFeedback(typeof(MMF_Particles));
        parts.Label = "Confetti";
        parts.BoundParticleSystem = confetti;
        parts.Mode = MMF_Particles.Modes.Emit;
        parts.EmitCount = 120;
        AddSound(full, "Assets/Audio/ball/sfx_ball_finish.wav", "Suara finish");

        // ---------------- Director ----------------
        var d = new GameObject("KS_JuiceLadderDirector").AddComponent<KSJuiceLadderDirector>();
        d.ball = ballGo.transform;
        d.miauw = miauwGo != null ? miauwGo.transform : null;
        d.eyesNormal = eyesNormal;
        d.eyesHappy = eyesHappy;
        d.bowl = bowl;
        d.fish = fish;
        d.startPos = startPos;
        d.endPos = endPos;
        d.ballScale = BallScale;
        d.ballRadius = 0.5f * BallScale;
        d.miauwScale = BallScale;
        d.stageLabel = stageLabel;
        d.stageBadge = badge;
        d.chips = chips;
        d.chipLabels = chipLabels;
        d.scorePanel = scorePanel.rectTransform;
        d.scoreText = scoreText;
        d.finishBanner = banner.rectTransform;
        d.finishBannerGroup = bannerGroup;
        d.shakeFreezeFeedback = shakeFreeze;
        d.fullImpactFeedback = full;

        EditorSceneManager.SaveScene(scene, ScenePath);
        Selection.activeGameObject = d.gameObject;
        Debug.Log("[Knowledge Sharing] Scene Juice Ladder dibuat: " + ScenePath +
                  (titikFinish == null ? " (Titik_Finish tidak ditemukan, pakai posisi dari dokumen)" : "") +
                  ". Set Game view ke 1920x1080, lalu tekan Play untuk merekam.");
    }

    // ------------------------------------------------------------------

    static GameObject Spawn(string fbx, Transform parent)
    {
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(MeshDir + fbx + ".fbx");
        if (asset == null)
        {
            Debug.LogWarning("[Knowledge Sharing] Model tidak ditemukan: " + fbx);
            return null;
        }
        var go = (GameObject)PrefabUtility.InstantiatePrefab(asset);
        if (parent != null) go.transform.SetParent(parent, false);
        go.transform.localPosition = Vector3.zero;
        return go;
    }

    static void MakeGlassTransparent(GameObject ball)
    {
        Material glass = null;
        foreach (var r in ball.GetComponentsInChildren<Renderer>(true))
        {
            var mats = r.sharedMaterials;
            bool changed = false;
            for (int i = 0; i < mats.Length; i++)
            {
                if (mats[i] == null || !mats[i].name.Contains("Kaca")) continue;
                if (glass == null) glass = CreateGlass(mats[i]);
                mats[i] = glass;
                changed = true;
            }
            if (changed) r.sharedMaterials = mats;
        }
    }

    static Material CreateGlass(Material src)
    {
        AssetDatabase.DeleteAsset(GlassPath);
        var m = new Material(Shader.Find("Standard")) { name = "KS_BolaKaca" };
        Color c = src.HasProperty("_Color") ? src.color : new Color(0.8f, 0.95f, 1f);
        c.a = 0.28f;
        m.color = c;
        m.SetFloat("_Mode", 3f);
        m.SetOverrideTag("RenderType", "Transparent");
        m.SetInt("_SrcBlend", (int)BlendMode.One);
        m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
        m.SetInt("_ZWrite", 0);
        m.DisableKeyword("_ALPHATEST_ON");
        m.DisableKeyword("_ALPHABLEND_ON");
        m.EnableKeyword("_ALPHAPREMULTIPLY_ON");
        m.SetFloat("_Glossiness", 0.9f);
        m.renderQueue = 3000;
        AssetDatabase.CreateAsset(m, GlassPath);
        return m;
    }

    static ParticleSystem MakeConfetti(Vector3 pos)
    {
        var go = new GameObject("Confetti");
        go.transform.position = pos;
        go.transform.rotation = Quaternion.Euler(-90f, 0f, 0f); // emit ke atas
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.playOnAwake = false;
        main.loop = false;
        main.duration = 1f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 1.8f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(5f, 9f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.24f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.gravityModifier = 1.2f;
        main.maxParticles = 300;
        var grad = new Gradient();
        grad.SetKeys(
            new[]
            {
                new GradientColorKey(new Color32(0xFF, 0x8A, 0x1F, 0xFF), 0f),
                new GradientColorKey(new Color32(0xFF, 0x5A, 0x8A, 0xFF), 0.33f),
                new GradientColorKey(new Color32(0x2E, 0xC5, 0xE8, 0xFF), 0.66f),
                new GradientColorKey(new Color32(0x8B, 0xCB, 0x3A, 0xFF), 1f),
            },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
        main.startColor = new ParticleSystem.MinMaxGradient(grad) { mode = ParticleSystemGradientMode.RandomColor };

        var emission = ps.emission;
        emission.rateOverTime = 0f;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 35f;
        shape.radius = 0.3f;

        var rot = ps.rotationOverLifetime;
        rot.enabled = true;
        rot.z = new ParticleSystem.MinMaxCurve(-6f, 6f);

        var r = go.GetComponent<ParticleSystemRenderer>();
        AssetDatabase.DeleteAsset(ConfettiMatPath);
        var mat = new Material(Shader.Find("Sprites/Default")) { name = "KS_Confetti" };
        AssetDatabase.CreateAsset(mat, ConfettiMatPath);
        r.sharedMaterial = mat;
        return ps;
    }

    static MMF_Player Player(Transform parent, string name)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        return go.AddComponent<MMF_Player>();
    }

    static void AddShake(MMF_Player p, MMPositionShaker shaker, float duration, float range, string label)
    {
        var f = (MMF_PositionShake)p.AddFeedback(typeof(MMF_PositionShake));
        f.Label = label;
        f.TargetShaker = shaker;
        f.Duration = duration;
        f.ShakeRange = range;
        f.ShakeSpeed = 35f;
        f.ShakeMainDirection = Vector3.up;
        f.RandomizeDirection = true;
        f.ShakeAltDirection = Vector3.right;
        f.UseAttenuation = true;
        f.AttenuationCurve = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0f));
    }

    static void AddFreeze(MMF_Player p, float duration)
    {
        var f = (MMF_FreezeFrame)p.AddFeedback(typeof(MMF_FreezeFrame));
        f.Label = "Freeze frame";
        f.FreezeFrameDuration = duration;
    }

    static void AddFlash(MMF_Player p, Image flash, Color color, float peakAlpha, float duration, string label)
    {
        var f = (MMF_Image)p.AddFeedback(typeof(MMF_Image));
        f.Label = label;
        f.BoundImage = flash;
        f.Mode = MMF_Image.Modes.OverTime;
        f.Duration = duration;
        f.ModifyColor = true;
        var g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(color, 0f), new GradientColorKey(color, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(peakAlpha, 0.12f), new GradientAlphaKey(0f, 1f) });
        f.ColorOverTime = g;
    }

    static void AddSound(MMF_Player p, string clipPath, string label)
    {
        var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(clipPath);
        if (clip == null) return;
        var f = (MMF_Sound)p.AddFeedback(typeof(MMF_Sound));
        f.Label = label;
        f.Sfx = clip;
        f.PlayMethod = MMF_Sound.PlayMethods.Cached;
    }

    static Transform FindDeep(Transform root, string name)
    {
        if (root.name == name) return root;
        foreach (Transform c in root)
        {
            var r = FindDeep(c, name);
            if (r != null) return r;
        }
        return null;
    }

    static Sprite Spr(string name) => AssetDatabase.LoadAssetAtPath<Sprite>(UI + name + ".png");

    static RectTransform Rect(Transform parent, string name)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    static Image Img(Transform parent, string name, Sprite sprite, Color color)
    {
        var img = Rect(parent, name).gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        img.raycastTarget = false;
        if (sprite != null && sprite.border != Vector4.zero) img.type = Image.Type.Sliced;
        return img;
    }

    static TMP_Text Text(Transform parent, string name, string text, float size, Color color, bool display)
    {
        var t = Rect(parent, name).gameObject.AddComponent<TextMeshProUGUI>();
        t.text = text;
        t.fontSize = size;
        t.color = color;
        t.alignment = TextAlignmentOptions.Center;
        t.raycastTarget = false;
        if (display) UIFonts.ApplyDisplay(t); else UIFonts.ApplyBody(t);
        return t;
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    static void Center(RectTransform rt, float w, float h, float x, float y)
    {
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(w, h);
        rt.anchoredPosition = new Vector2(x, y);
    }

    static void Anchor(RectTransform rt, Vector2 corner, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = rt.anchorMax = rt.pivot = corner;
        rt.sizeDelta = size;
        rt.anchoredPosition = pos;
    }
}
