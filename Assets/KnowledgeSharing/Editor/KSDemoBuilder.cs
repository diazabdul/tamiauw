using MoreMountains.Feedbacks;
using MoreMountains.Tools;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Membuat scene demo Knowledge Sharing (DOTween + Feel) di Assets/KnowledgeSharing/KS_Demo.unity.
// Tidak menyentuh scene atau prefab game. Aman dijalankan ulang: scene lama ditimpa.
public static class KSDemoBuilder
{
    const string ScenePath = "Assets/KnowledgeSharing/KS_Demo.unity";
    const string UI = "Assets/2D/tamiauw-ui-png-v1/1x/";

    static readonly Color Ink = new Color32(0x2B, 0x1E, 0x3F, 0xFF);
    static readonly Color HeartRed = new Color32(0xFF, 0x3B, 0x3B, 0xFF);
    static readonly Color Gold = new Color32(0xFF, 0xC8, 0x3D, 0xFF);
    static readonly Color LockBlue = new Color(0.45f, 0.6f, 0.85f);

    [MenuItem("Tools/Knowledge Sharing/Build Demo Scene", priority = 200)]
    public static void Build()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // Kamera, audio, time manager (dibutuhkan MMF_FreezeFrame)
        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color32(0xFF, 0xB8, 0x77, 0xFF);
        camGo.AddComponent<AudioListener>();
        new GameObject("MMTimeManager").AddComponent<MMTimeManager>();

        // Canvas 1920x1080
        var canvasGo = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        Transform canvas = canvasGo.transform;

        Stretch(Img(canvas, "Background", Spr("ui_bg_menu"), Color.white));

        // Semua konten momen ada di ShakeRoot supaya bisa digetarkan Feel.
        RectTransform shakeRoot = Rect(canvas, "ShakeRoot");
        Stretch(shakeRoot);
        var shaker = shakeRoot.gameObject.AddComponent<MMPositionShaker>();
        shaker.Mode = MMPositionShaker.Modes.RectTransform;

        // ---------------- Momen 1: nyawa ----------------
        RectTransform heartsGroup = Rect(shakeRoot, "M1_Nyawa");
        Center(heartsGroup, 640, 240, 0, 20);
        Image hudPanel = Img(heartsGroup, "PanelHUD", Spr("ui_panel_hud"), Color.white);
        Stretch(hudPanel.rectTransform);
        var hearts = new RectTransform[3];
        var heartImages = new Image[3];
        for (int i = 0; i < 3; i++)
        {
            Image slot = Img(heartsGroup, "Slot" + (i + 1), Spr("ui_heart_slot"), Color.white);
            Center(slot.rectTransform, 140, 140, -180 + i * 180, 0);
            Image heart = Img(slot.rectTransform, "Heart", Spr("ui_heart"), HeartRed);
            Stretch(heart.rectTransform);
            hearts[i] = heart.rectTransform;
            heartImages[i] = heart;
        }

        // ---------------- Momen 2: menang ----------------
        RectTransform winGroup = Rect(shakeRoot, "M2_Menang");
        Stretch(winGroup);
        Image modal = Img(winGroup, "PanelMenang", Spr("ui_panel_modal"), Color.white);
        Center(modal.rectTransform, 960, 560, 0, 20);
        Image trophy = Img(modal.rectTransform, "Piala", Spr("ui_icon_trophy"), Gold);
        Center(trophy.rectTransform, 180, 180, 0, 140);
        TMP_Text winTitle = Text(modal.rectTransform, "Title", "PLAYER A MENANG!", 96, Ink, true);
        Center(winTitle.rectTransform, 900, 120, 0, -40);
        TMP_Text winSub = Text(modal.rectTransform, "Skor", "Skor 3 – 1", 52, Ink, false);
        Center(winSub.rectTransform, 900, 80, 0, -150);

        // ---------------- Momen 3: hukuman ----------------
        RectTransform punishGroup = Rect(shakeRoot, "M3_Hukuman");
        Stretch(punishGroup);
        Image bannerImg = Img(punishGroup, "Banner", Spr("ui_banner"), LockBlue);
        Center(bannerImg.rectTransform, 1100, 170, 0, 90);
        var bannerGroup = bannerImg.gameObject.AddComponent<CanvasGroup>();
        TMP_Text bannerText = Text(bannerImg.rectTransform, "BannerText", "MEJA TERKUNCI!", 88, Color.white, true);
        Stretch(bannerText.rectTransform);
        Image barFrame = Img(punishGroup, "BarFrame", Spr("ui_bar_frame"), Color.white);
        Center(barFrame.rectTransform, 720, 56, 0, -110);
        Image barFill = Img(barFrame.rectTransform, "BarFill", Spr("ui_bar_fill"), new Color(0.957f, 0.941f, 0.98f));
        barFill.type = Image.Type.Filled;
        barFill.fillMethod = Image.FillMethod.Horizontal;
        barFill.fillOrigin = (int)Image.OriginHorizontal.Left;
        Center(barFill.rectTransform, 704, 40, 0, 0);
        Image lockIcon = Img(barFrame.rectTransform, "IkonKunci", Spr("ui_icon_lock"), LockBlue);
        Center(lockIcon.rectTransform, 80, 80, -410, 0);

        // ---------------- Overlay (tidak ikut bergetar) ----------------
        Image flash = Img(canvas, "Flash", null, new Color(1, 1, 1, 0));
        Stretch(flash.rectTransform);

        Image badge = Img(canvas, "ModeBadge", Spr("ui_badge"), Color.white);
        var badgeRt = badge.rectTransform;
        badgeRt.anchorMin = badgeRt.anchorMax = badgeRt.pivot = new Vector2(0, 1);
        badgeRt.sizeDelta = new Vector2(620, 88);
        badgeRt.anchoredPosition = new Vector2(64, -56);
        TMP_Text modeLabel = Text(badgeRt, "ModeText", "C · DOTWEEN + FEEL", 44, Ink, true);
        Stretch(modeLabel.rectTransform);

        TMP_Text momentLabel = Text(canvas, "MomentText", "Nyawa berkurang", 64, Ink, true);
        var mrt = momentLabel.rectTransform;
        mrt.anchorMin = mrt.anchorMax = mrt.pivot = new Vector2(0.5f, 0);
        mrt.sizeDelta = new Vector2(1600, 100);
        mrt.anchoredPosition = new Vector2(0, 70);

        TMP_Text hint = Text(canvas, "Hint", "", 28, Ink, false);
        var hrt = hint.rectTransform;
        hrt.anchorMin = hrt.anchorMax = hrt.pivot = new Vector2(1, 1);
        hrt.sizeDelta = new Vector2(900, 60);
        hrt.anchoredPosition = new Vector2(-64, -70);
        hint.alignment = TextAlignmentOptions.Right;

        // ---------------- Feel: MMF_Player per momen ----------------
        Transform fbRoot = new GameObject("Feedbacks").transform;

        MMF_Player life = Player(fbRoot, "Feel_NyawaBerkurang");
        AddShake(life, shaker, 0.3f, 28f, "Getar layar");
        AddFlash(life, flash, new Color(1f, 0.23f, 0.23f), 0.5f, 0.35f, "Flash merah");
        AddPunch(life, heartsGroup, 1.12f, 0.25f, "Punch panel HUD");
        AddFreeze(life, 0.06f);
        AddSound(life, "Assets/Audio/ball/sfx_life_lost.wav", "Suara nyawa hilang");

        MMF_Player win = Player(fbRoot, "Feel_BolaFinish");
        AddPunch(win, modal.rectTransform, 1.12f, 0.3f, "Punch panel menang");
        AddShake(win, shaker, 0.25f, 18f, "Getar layar");
        AddFlash(win, flash, Color.white, 0.7f, 0.3f, "Flash putih");
        AddFreeze(win, 0.05f);
        AddSound(win, "Assets/Audio/match/sfx_match_win.wav", "Suara menang");

        MMF_Player punish = Player(fbRoot, "Feel_HukumanMeja");
        AddShake(punish, shaker, 0.45f, 36f, "Getar meja");
        AddFlash(punish, flash, LockBlue, 0.45f, 0.4f, "Flash biru");
        AddPunch(punish, barFrame.rectTransform, 1.15f, 0.3f, "Punch bar hukuman");
        AddFreeze(punish, 0.08f);
        AddSound(punish, "Assets/Audio/table/sfx_table_punish_lock.wav", "Suara meja terkunci");

        // ---------------- Director ----------------
        var director = new GameObject("KS_DemoDirector").AddComponent<KSDemoDirector>();
        director.modeBadge = badge;
        director.modeLabel = modeLabel;
        director.momentLabel = momentLabel;
        director.hintLabel = hint;
        director.heartsGroup = heartsGroup.gameObject;
        director.hearts = hearts;
        director.heartImages = heartImages;
        director.lifeLostFeedback = life;
        director.winGroup = winGroup.gameObject;
        director.winPanel = modal.rectTransform;
        director.trophy = trophy.rectTransform;
        director.winFeedback = win;
        director.punishGroup = punishGroup.gameObject;
        director.banner = bannerImg.rectTransform;
        director.bannerGroup = bannerGroup;
        director.barFill = barFill;
        director.punishFeedback = punish;
        director.barLockColor = LockBlue;

        System.IO.Directory.CreateDirectory("Assets/KnowledgeSharing");
        EditorSceneManager.SaveScene(scene, ScenePath);
        Selection.activeGameObject = director.gameObject;
        Debug.Log("[Knowledge Sharing] Scene demo dibuat: " + ScenePath +
                  ". Set Game view ke 1920x1080, lalu tekan Play untuk merekam.");
    }

    // ------------------------------------------------------------------
    // Feel helpers
    // ------------------------------------------------------------------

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
        f.ShakeSpeed = 40f;
        f.ShakeMainDirection = Vector3.right;
        f.RandomizeDirection = true;
        f.ShakeAltDirection = Vector3.up;
        f.UseAttenuation = true;
        f.AttenuationCurve = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0f));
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
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(peakAlpha, 0.15f), new GradientAlphaKey(0f, 1f) });
        f.ColorOverTime = g;
    }

    static void AddPunch(MMF_Player p, Transform target, float peak, float duration, string label)
    {
        var f = (MMF_Scale)p.AddFeedback(typeof(MMF_Scale));
        f.Label = label;
        f.AnimateScaleTarget = target;
        f.Mode = MMF_Scale.Modes.Absolute;
        f.AnimateScaleDuration = duration;
        f.UniformScaling = true;
        f.RemapCurveZero = 1f;
        f.RemapCurveOne = peak;
        f.AnimateScaleTweenX = new MMTweenType(new AnimationCurve(
            new Keyframe(0f, 0f), new Keyframe(0.3f, 1f), new Keyframe(1f, 0f)), "AnimateX");
    }

    static void AddFreeze(MMF_Player p, float duration)
    {
        var f = (MMF_FreezeFrame)p.AddFeedback(typeof(MMF_FreezeFrame));
        f.Label = "Freeze frame";
        f.FreezeFrameDuration = duration;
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

    // ------------------------------------------------------------------
    // UI helpers
    // ------------------------------------------------------------------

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

    static void Stretch(Image img) => Stretch(img.rectTransform);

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
}
