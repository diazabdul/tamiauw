using MoreMountains.Feedbacks;
using MoreMountains.Tools;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

// Membuat efek Feel placeholder untuk peringatan dan hukuman meja. Hanya MENAMBAH objek baru:
// - GameFeedbacks.prefab   : getar meja (lewat TableShakeSource)
// - GameUI_Canvas.prefab   : warna bar meja (child baru "TableFeedbacks_UI")
// Aman dijalankan ulang: bagian yang sudah ada dilewati. Hapus objek placeholder untuk membuat ulang.
public static class FeedbackPlaceholderBuilder
{
    const string TableRootName = "TablePlaceholderFeedbacks";
    const string UIRootName = "TableFeedbacks_UI";
    const string CalloutRootName = "TableCallout_UI";

    static readonly Color WarningColor = new Color(1f, 0.85f, 0.2f);
    static readonly Color LockColor = new Color(0.45f, 0.6f, 0.85f);
    static readonly Color ReverseColor = new Color(0.75f, 0.4f, 1f);

    [MenuItem("Tools/Maze Rivals/Setup Placeholder Feedbacks (Meja)", priority = 60)]
    public static void Setup()
    {
        bool table = SetupTableShake();
        bool ui = SetupBarUI();
        bool callout = SetupCalloutUI();
        AssetDatabase.SaveAssets();

        Debug.Log("Placeholder feedback: getar meja " + (table ? "dibuat" : "dilewati (sudah ada)")
            + ", UI bar " + (ui ? "dibuat" : "dilewati (sudah ada / bar tidak ditemukan)")
            + ", banner + ikon status " + (callout ? "dibuat" : "dilewati (sudah ada)") + ".");
    }

    // ================================================================
    // Getar meja
    // ================================================================

    static bool SetupTableShake()
    {
        SceneBuilderBootstrapper.EnsureGameFeedbacksPrefab();
        string path = SceneBuilderBootstrapper.GameFeedbacksPrefabPath;
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            if (root.transform.Find(TableRootName) != null) return false;

            TableShakeSource source = root.GetComponentInChildren<TableShakeSource>(true);
            if (source == null)
            {
                var go = new GameObject("TableShakeSource");
                go.transform.SetParent(root.transform, false);
                source = go.AddComponent<TableShakeSource>();
            }

            MMRotationShaker shaker = source.GetComponent<MMRotationShaker>();
            if (shaker == null) shaker = source.gameObject.AddComponent<MMRotationShaker>();
            shaker.Mode = MMRotationShaker.Modes.Transform;
            shaker.TargetTransform = source.transform;

            GameObject group = new GameObject(TableRootName);
            group.transform.SetParent(root.transform, false);
            TableEventListener listener = group.AddComponent<TableEventListener>();

            // Getar halus terus-menerus selama peringatan.
            MMF_Player warning = CreatePlayer(group.transform, "Meja_Peringatan");
            AddRotationShake(warning, shaker, 30f, 0.5f, 35f, new Vector3(1f, 0f, 1f), false);

            // Hentakan saat terkunci.
            MMF_Player lockHit = CreatePlayer(group.transform, "Meja_Kunci");
            AddRotationShake(lockHit, shaker, 0.4f, 3f, 45f, new Vector3(1f, 0f, 1f), true);

            // Goyangan saat kontrol terbalik.
            MMF_Player reverse = CreatePlayer(group.transform, "Meja_Reverse");
            AddRotationShake(reverse, shaker, 0.7f, 2.5f, 14f, new Vector3(0f, 0f, 1f), true);

            // Getar kecil saat hukuman selesai.
            MMF_Player end = CreatePlayer(group.transform, "Meja_Selesai");
            AddRotationShake(end, shaker, 0.25f, 1f, 40f, new Vector3(1f, 0f, 1f), true);

            Bind(listener.onWarningStart, warning, true);
            Bind(listener.onWarningEnd, warning, false);
            Bind(listener.onLockStart, lockHit, true);
            Bind(listener.onReverseStart, reverse, true);
            Bind(listener.onPunishmentEnd, end, true);

            PrefabUtility.SaveAsPrefabAsset(root, path);
            return true;
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    static void AddRotationShake(MMF_Player player, MMRotationShaker shaker, float duration, float rangeDegrees,
        float speed, Vector3 direction, bool decay)
    {
        var f = (MMF_RotationShake)player.AddFeedback(typeof(MMF_RotationShake));
        f.TargetShaker = shaker;
        f.Duration = duration;
        f.ShakeRange = rangeDegrees;
        f.ShakeSpeed = speed;
        f.ShakeMainDirection = direction;
        f.UseAttenuation = decay;
        if (decay)
            f.AttenuationCurve = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0f));
    }

    // ================================================================
    // UI bar meja
    // ================================================================

    static bool SetupBarUI()
    {
        string path = SceneBuilderBootstrapper.GameUIPrefabPath;
        if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null) return false;

        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            if (FindDeep(root.transform, UIRootName) != null) return false;

            GameUI gameUI = root.GetComponentInChildren<GameUI>(true);
            if (gameUI == null) return false;

            var so = new SerializedObject(gameUI);
            Image barA = so.FindProperty("holdBarPlayerA").objectReferenceValue as Image;
            Image barB = so.FindProperty("holdBarPlayerB").objectReferenceValue as Image;
            if (barA == null && barB == null) return false;

            GameObject group = new GameObject(UIRootName, typeof(RectTransform));
            group.transform.SetParent(gameUI.transform, false);
            TableEventListener listener = group.AddComponent<TableEventListener>();

            // Kedip kuning selama peringatan (loop sampai dihentikan).
            MMF_Player warning = CreatePlayer(group.transform, "Bar_Peringatan");
            AddBlink(warning, barA, 0.4f);
            AddBlink(warning, barB, 0.4f);
            var looper = (MMF_Looper)warning.AddFeedback(typeof(MMF_Looper));
            looper.PauseDuration = 0.4f;
            looper.InfiniteLoop = true;

            // Warna bar selama hukuman, dan kembali ke warna asli setelahnya.
            MMF_Player lockColor = CreatePlayer(group.transform, "Bar_Kunci");
            AddInstantColor(lockColor, barA, LockColor);
            AddInstantColor(lockColor, barB, LockColor);

            MMF_Player reverseColor = CreatePlayer(group.transform, "Bar_Reverse");
            AddInstantColor(reverseColor, barA, ReverseColor);
            AddInstantColor(reverseColor, barB, ReverseColor);

            MMF_Player restore = CreatePlayer(group.transform, "Bar_WarnaAsli");
            if (barA != null) AddInstantColor(restore, barA, barA.color);
            if (barB != null) AddInstantColor(restore, barB, barB.color);

            Bind(listener.onWarningStart, warning, true);
            Bind(listener.onWarningEnd, warning, false);
            Bind(listener.onWarningEnd, restore, true);
            Bind(listener.onLockStart, lockColor, true);
            Bind(listener.onReverseStart, reverseColor, true);
            Bind(listener.onPunishmentEnd, restore, true);

            PrefabUtility.SaveAsPrefabAsset(root, path);
            return true;
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    static void AddBlink(MMF_Player player, Image image, float duration)
    {
        if (image == null) return;
        var f = (MMF_Image)player.AddFeedback(typeof(MMF_Image));
        f.BoundImage = image;
        f.Mode = MMF_Image.Modes.OverTime;
        f.Duration = duration;
        f.ModifyColor = true;
        f.ColorOverTime = MakeGradient(image.color, WarningColor, image.color);
    }

    static void AddInstantColor(MMF_Player player, Image image, Color color)
    {
        if (image == null) return;
        var f = (MMF_Image)player.AddFeedback(typeof(MMF_Image));
        f.BoundImage = image;
        f.Mode = MMF_Image.Modes.Instant;
        f.ModifyColor = true;
        f.InstantColor = color;
    }

    // ================================================================
    // Banner callout + ikon status
    // ================================================================

    static bool SetupCalloutUI()
    {
        string path = SceneBuilderBootstrapper.GameUIPrefabPath;
        if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null) return false;

        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            if (FindDeep(root.transform, CalloutRootName) != null) return false;

            GameUI gameUI = root.GetComponentInChildren<GameUI>(true);
            if (gameUI == null) return false;

            GameObject group = new GameObject(CalloutRootName, typeof(RectTransform));
            group.transform.SetParent(gameUI.transform, false);
            Stretch((RectTransform)group.transform);
            group.transform.SetAsLastSibling();
            TableEventListener listener = group.AddComponent<TableEventListener>();

            // Banner besar di tengah layar (berjalan dengan unscaled time, tidak ikut slow motion).
            MMF_Player lockBanner = CreateBanner(group.transform, "Banner_Kunci", "TABLE LOCKED!", LockColor);
            MMF_Player reverseBanner = CreateBanner(group.transform, "Banner_Reverse", "CONTROLS REVERSED!", ReverseColor);
            Bind(listener.onLockStart, lockBanner, true);
            Bind(listener.onReverseStart, reverseBanner, true);

            // Ikon status di wadah meja (hanya terlihat di panel pemain yang sedang jadi meja).
            var so = new SerializedObject(gameUI);
            foreach (string field in new[] { "tableWidgetPlayerA", "tableWidgetPlayerB" })
            {
                GameObject wrapper = so.FindProperty(field).objectReferenceValue as GameObject;
                if (wrapper == null) continue;

                GameObject lockBadge = CreateBadge(wrapper.transform, "Status_Kunci", "TERKUNCI", LockColor);
                GameObject reverseBadge = CreateBadge(wrapper.transform, "Status_Reverse", "TERBALIK", ReverseColor);

                BindActive(listener.onLockStart, lockBadge, true);
                BindActive(listener.onLockEnd, lockBadge, false);
                BindActive(listener.onReverseStart, reverseBadge, true);
                BindActive(listener.onReverseEnd, reverseBadge, false);
            }

            PrefabUtility.SaveAsPrefabAsset(root, path);
            return true;
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    static MMF_Player CreateBanner(Transform parent, string name, string text, Color color)
    {
        GameObject banner = new GameObject(name, typeof(RectTransform));
        banner.transform.SetParent(parent, false);
        var rt = (RectTransform)banner.transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        // Figma: banner 1100x175 dengan sisi atas di y=470 (pusatnya 17.5px di bawah tengah layar).
        rt.sizeDelta = new Vector2(1100f, 175f);
        rt.anchoredPosition = new Vector2(0f, -17.5f);

        var bg = banner.AddComponent<Image>();
        bg.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/2D/tamiauw-ui-png-v1/1x/ui_banner.png");
        bg.type = bg.sprite != null ? Image.Type.Sliced : Image.Type.Simple;
        bg.color = color;
        bg.raycastTarget = false;

        var group = banner.AddComponent<CanvasGroup>();
        group.alpha = 0f;
        group.blocksRaycasts = false;
        group.interactable = false;

        GameObject label = new GameObject("Text", typeof(RectTransform));
        label.transform.SetParent(banner.transform, false);
        Stretch((RectTransform)label.transform);
        var tmp = label.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = 88;
        tmp.fontStyle = FontStyles.Normal;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Color.white;
        tmp.raycastTarget = false;
        UIFonts.ApplyDisplay(tmp);

        MMF_Player player = CreatePlayer(parent, name + "_Player");
        player.ForceTimescaleMode = true;
        player.ForcedTimescaleMode = TimescaleModes.Unscaled;

        var fade = (MMF_CanvasGroup)player.AddFeedback(typeof(MMF_CanvasGroup));
        fade.TargetCanvasGroup = group;
        fade.Mode = MMF_FeedbackBase.Modes.OverTime;
        fade.Duration = 1.1f;
        fade.AlphaCurve = new MMTweenType(new AnimationCurve(
            new Keyframe(0f, 0f), new Keyframe(0.08f, 1f), new Keyframe(0.75f, 1f), new Keyframe(1f, 0f)));

        var punch = (MMF_Scale)player.AddFeedback(typeof(MMF_Scale));
        punch.AnimateScaleTarget = banner.transform;
        punch.Mode = MMF_Scale.Modes.Absolute;
        punch.AnimateScaleDuration = 0.3f;
        punch.UniformScaling = true;
        punch.RemapCurveZero = 1f;
        punch.RemapCurveOne = 1.35f;
        punch.AnimateScaleTweenX = new MMTweenType(new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0f)), "AnimateX");

        return player;
    }

    static GameObject CreateBadge(Transform wrapper, string name, string text, Color color)
    {
        // HUD dari Figma sudah punya badge status di baris label meter: pakai itu.
        Transform existing = FindDeep(wrapper, name);
        if (existing != null) return existing.gameObject;

        GameObject badge = new GameObject(name, typeof(RectTransform));
        badge.transform.SetParent(wrapper, false);
        var rt = (RectTransform)badge.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.sizeDelta = new Vector2(220f, 48f);
        rt.anchoredPosition = new Vector2(0f, 8f);

        // Jangan ikut LayoutGroup di wadah, supaya tata letak buatanmu tidak bergeser.
        badge.AddComponent<LayoutElement>().ignoreLayout = true;

        var bg = badge.AddComponent<Image>();
        bg.color = color;
        bg.raycastTarget = false;

        GameObject label = new GameObject("Text", typeof(RectTransform));
        label.transform.SetParent(badge.transform, false);
        Stretch((RectTransform)label.transform);
        var tmp = label.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = 28;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Color.white;
        tmp.raycastTarget = false;
        UIFonts.ApplyBody(tmp);

        badge.SetActive(false);
        return badge;
    }

    static void BindActive(UnityEvent evt, GameObject target, bool active)
    {
        UnityEventTools.AddBoolPersistentListener(evt, new UnityAction<bool>(target.SetActive), active);
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    // ================================================================
    // Helpers
    // ================================================================

    static MMF_Player CreatePlayer(Transform parent, string name)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        return go.AddComponent<MMF_Player>();
    }

    static void Bind(UnityEvent evt, MMF_Player player, bool play)
    {
        UnityAction action = play ? new UnityAction(player.PlayFeedbacks) : new UnityAction(player.StopFeedbacks);
        UnityEventTools.AddPersistentListener(evt, action);
    }

    static Gradient MakeGradient(Color a, Color b, Color c)
    {
        var g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(a, 0f), new GradientColorKey(b, 0.5f), new GradientColorKey(c, 1f) },
            new[] { new GradientAlphaKey(a.a, 0f), new GradientAlphaKey(b.a, 0.5f), new GradientAlphaKey(c.a, 1f) });
        return g;
    }

    static Transform FindDeep(Transform parent, string name)
    {
        foreach (Transform child in parent)
        {
            if (child.name == name) return child;
            Transform found = FindDeep(child, name);
            if (found != null) return found;
        }
        return null;
    }
}
