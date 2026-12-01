using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

// Layar penuh dari Figma: "Round intro / Swap Roles" (9:204) dan "Match Results" (9:306), kanvas 1920x1080.
// Menu di bawah membangun ulang HANYA kedua layar di dalam GameUI_Canvas.prefab; HUD tidak disentuh.
public static partial class HudBuilder
{
    static readonly Color Cream = new Color32(0xFF, 0xF6, 0xE5, 0xFF);
    static readonly Color Gold = new Color32(0xFF, 0xD2, 0x3F, 0xFF);

    // Disc sprite ui_skill_frame (104x110): lingkaran 96 dengan padding transparan 4 di atas/kiri/kanan dan 10 di bawah
    // (bayangan). Anchor proporsional membuat disc ikut membesar mengikuti kotaknya.
    const float DiscPadSide = 4f / 96f;
    const float DiscPadBottom = 10f / 96f;

    [MenuItem("Tools/Maze Rivals/Build Round Screens from Figma", priority = 62)]
    static void RunScreens()
    {
        string path = SceneBuilderBootstrapper.GameUIPrefabPath;
        if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
        {
            EditorUtility.DisplayDialog("Prefab tidak ada", "Jalankan Build HUD from Figma dulu.", "OK");
            return;
        }

        if (UIFonts.Body == null || UIFonts.Display == null)
        {
            EditorUtility.DisplayDialog("Font tidak ditemukan", "Pastikan font TMP ada di Assets/Font/.", "OK");
            return;
        }

        Refs.Clear();
        RefLists.Clear();
        _missingSprites = 0;

        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            GameUI ui = root.GetComponent<GameUI>();
            if (ui == null) { Debug.LogError("GameUI tidak ada di " + path); return; }

            // Hanya layar yang dibangun ulang; HUD dan efek Feel tetap.
            foreach (string name in new[] { "SwapPanel", "MatchEndPanel", "PausePanel" })
            {
                Transform old = root.transform.Find(name);
                if (old != null) Object.DestroyImmediate(old.gameObject);
            }

            BuildSwapScreen(root.transform);
            BuildMatchResultsScreen(root.transform);
            BuildPauseMenu(root.transform);
            WireGameUI(ui);
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }

        AssetDatabase.SaveAssets();
        Debug.Log("Layar Swap Roles, Match Results, dan Pause Menu dibangun di " + path +
            (_missingSprites > 0 ? " | PERINGATAN: " + _missingSprites + " sprite tidak ditemukan." : ""));
    }

    // ================================================================
    // Swap Roles
    // ================================================================

    static void BuildSwapScreen(Transform root)
    {
        Image bg = NewImage("SwapPanel", root, null, new Color(Night.r, Night.g, Night.b, 0.75f), false, stretch: true);
        RectTransform screen = bg.rectTransform;
        var ui = screen.gameObject.AddComponent<SwapScreenUI>();

        TextMeshProUGUI title = NewText("Title", screen, "Swap Roles!", 128, Color.white, TextAlignmentOptions.Center, display: true);
        Anchor(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(1400f, 141f), new Vector2(0f, -70f));

        TextMeshProUGUI round = NewText("RoundText", screen, "ROUND 1 OF 4", 30, new Color(1f, 1f, 1f, 0.8f), TextAlignmentOptions.Center, spacing: 3.6f);
        Anchor(round.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(700f, 36f), new Vector2(0f, -230f));

        RoleCardUI cardA = BuildRoleCard(screen, true);
        RoleCardUI cardB = BuildRoleCard(screen, false);

        // Ikon tukar di antara kedua kartu (Figma 9:295: lingkaran krem 132).
        RectTransform swapIcon = NewRT("SwapIcon", screen);
        Anchor(swapIcon, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(132f, 132f), new Vector2(0f, -86f));
        BuildDisc(swapIcon, Cream);
        Image swapGlyph = NewImage("Icon", swapIcon, "ui_icon_reverse", Ink, false);
        Anchor(swapGlyph.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(76f, 76f), new Vector2(0f, 3f));

        // "Press [Space] to continue"
        RectTransform prompt = NewRT("ContinuePrompt", screen);
        Anchor(prompt, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(560f, 61f), new Vector2(0f, 21f));
        HLG(prompt, 14f, TextAnchor.MiddleCenter);
        Fit(prompt, true, true);
        NewText("Press", prompt, "Press", 34, Color.white, TextAlignmentOptions.Left);
        BuildKeycap(prompt, "Space", hPad: 48);
        NewText("ToContinue", prompt, "to continue", 34, Color.white, TextAlignmentOptions.Left);

        var so = new SerializedObject(ui);
        SetRef(so, "title", title);
        SetRef(so, "roundText", round);
        SetRef(so, "cardA", cardA);
        SetRef(so, "cardB", cardB);
        SetRef(so, "swapIcon", swapIcon.gameObject);
        so.ApplyModifiedPropertiesWithoutUndo();

        screen.gameObject.SetActive(false);
        Refs["swapScreen"] = ui;
    }

    // Kartu peran 660 lebar, auto-layout vertikal: plat nama, potret 260, peran, tujuan, garis, petunjuk kontrol.
    static RoleCardUI BuildRoleCard(RectTransform screen, bool isA)
    {
        string s = isA ? "A" : "B";
        RectTransform card = NewRT("RoleCard" + s, screen);
        Anchor(card, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(660f, 560f),
            new Vector2(isA ? 150f : 1110f, -290f));
        NewImage("Bg", card, "ui_panel_modal", Color.white, true, stretch: true);

        // Tepi 6 + padding 40/36 dari Figma; bawah ditambah bayangan 12.
        VerticalLayoutGroup vlg = VLG(card, 18f, TextAnchor.UpperCenter, new RectOffset(46, 46, 42, 58));
        vlg.childForceExpandWidth = false;
        Fit(card, false, true);

        Color accent = isA ? AccentA : AccentB;

        // Plat nama
        RectTransform badge = NewRT("Nickname", card);
        Image badgeBg = NewImage("Bg", badge, "ui_badge", accent, true, stretch: true);
        IgnoreLayout(badgeBg.gameObject);
        HLG(badge, 8f, TextAnchor.MiddleCenter, new RectOffset(24, 24, 0, 4));
        Elem(badge, -1f, 53f);
        TextMeshProUGUI nick = NewText("Text", badge, "Player " + s, 24, Ink, TextAlignmentOptions.Center);

        // Potret 260
        RectTransform discBox = NewRT("Portrait", card);
        Elem(discBox, 260f, 260f);
        Image disc = BuildDisc(discBox, accent);
        Image portrait = NewImage("Face", discBox, null, Color.white, false);
        portrait.preserveAspect = true;
        portrait.enabled = false;
        portrait.rectTransform.anchorMin = new Vector2(0.03f, 0.03f);
        portrait.rectTransform.anchorMax = new Vector2(0.97f, 0.97f);
        portrait.rectTransform.offsetMin = portrait.rectTransform.offsetMax = Vector2.zero;

        // Peran: ikon 67 + teks 84
        RectTransform role = NewRT("RoleLabel", card);
        HLG(role, 14f, TextAnchor.MiddleCenter);
        Image roleIcon = NewImage("Icon", role, isA ? "ui_icon_ball" : "ui_icon_table", Ink, false);
        Elem(roleIcon, 67f, 67f);
        TextMeshProUGUI roleText = NewText("Text", role, isA ? "BALL" : "TABLE", 84, Ink, TextAlignmentOptions.Left, display: true);

        // Tujuan
        TextMeshProUGUI goal = NewText("Goal", card, "", 30, Ink, TextAlignmentOptions.Center);
        goal.enableWordWrapping = true;
        Elem(goal, 560f, -1f);

        // Garis pemisah
        Image divider = NewImage("Divider", card, null, new Color(Ink.r, Ink.g, Ink.b, 0.15f), false);
        Elem(divider, 560f, 5f);

        // Petunjuk kontrol (keyboard): kartu A = WASD + Q, kartu B = panah + Right Shift.
        RectTransform hint = NewRT("ControlsHint", card);
        HLG(hint, 28f, TextAnchor.MiddleCenter);

        RectTransform move = NewRT("Move", hint);
        HLG(move, 10f, TextAnchor.MiddleCenter);
        ControlsHintUI hintUi = BuildMoveHint(move, labelFirst: true, isTable: !isA);

        RectTransform skill = NewRT("Skill", hint);
        HLG(skill, 10f, TextAnchor.MiddleCenter);
        Image skillIcon = NewImage("Icon", skill, isA ? "ui_icon_boost" : "ui_icon_trap", accent, false);
        Elem(skillIcon, 36f, 36f);
        TextMeshProUGUI skillLabel = NewText("Label", skill, isA ? "BOOST" : "TRAP", 22, Secondary, TextAlignmentOptions.Left, spacing: 1.76f);
        Keycap skillCap = BuildKeycap(skill, isA ? "Q" : "R Shift").GetComponent<Keycap>();
        WireSkillKey(hintUi, skillCap);

        var ui = card.gameObject.AddComponent<RoleCardUI>();
        var so = new SerializedObject(ui);
        SetRef(so, "nickname", nick);
        SetRefs(so, "accentTargets", badgeBg);
        SetRef(so, "portraitDisc", disc);
        SetRef(so, "portrait", portrait);
        SetRef(so, "roleIcon", roleIcon);
        SetRef(so, "roleText", roleText);
        SetRef(so, "goalText", goal);
        SetRef(so, "controlsHint", hint.gameObject);
        SetRef(so, "hints", hintUi);
        SetRef(so, "skillIcon", skillIcon);
        SetRef(so, "skillLabel", skillLabel);
        SetRef(so, "iconTable", LoadSprite("ui_icon_table"));
        SetRef(so, "iconBall", LoadSprite("ui_icon_ball"));
        SetRef(so, "iconTrap", LoadSprite("ui_icon_trap"));
        SetRef(so, "iconBoost", LoadSprite("ui_icon_boost"));
        so.ApplyModifiedPropertiesWithoutUndo();
        return ui;
    }

    // Lingkaran bergaris tinta dengan bayangan: sprite ui_skill_frame direntangkan proporsional ke kotak induk.
    static Image BuildDisc(RectTransform box, Color color)
    {
        Image disc = NewImage("Disc", box, "ui_skill_frame", color, false);
        disc.preserveAspect = false;
        RectTransform rt = disc.rectTransform;
        rt.anchorMin = new Vector2(-DiscPadSide, -DiscPadBottom);
        rt.anchorMax = new Vector2(1f + DiscPadSide, 1f + DiscPadSide);
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        return disc;
    }

    // ================================================================
    // Match Results
    // ================================================================

    static void BuildMatchResultsScreen(Transform root)
    {
        Image bg = NewImage("MatchEndPanel", root, null, new Color(Night.r, Night.g, Night.b, 0.82f), false, stretch: true);
        RectTransform screen = bg.rectTransform;
        var ui = screen.gameObject.AddComponent<MatchResultsUI>();

        TextMeshProUGUI title = NewText("Title", screen, "Match Over", 72, new Color(1f, 1f, 1f, 0.9f), TextAlignmentOptions.Center, display: true);
        Anchor(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(1000f, 86f), new Vector2(0f, -48f));

        // Pemenang: trofi + "Player A Wins!" + trofi
        RectTransform callout = NewRT("WinnerCallout", screen);
        Anchor(callout, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(900f, 156f), new Vector2(0f, -140f));
        HLG(callout, 24f, TextAnchor.MiddleCenter);
        Fit(callout, true, true);
        Image trophyL = NewImage("TrophyLeft", callout, "ui_icon_trophy", Gold, false);
        Elem(trophyL, 110f, 110f);
        TextMeshProUGUI headline = NewText("Headline", callout, "Player A Wins!", 130, AccentA, TextAlignmentOptions.Center, display: true);
        Image trophyR = NewImage("TrophyRight", callout, "ui_icon_trophy", Gold, false);
        Elem(trophyR, 110f, 110f);

        // Kolom: kiri = pemenang (besar), kanan = lawan; dasar kartu skor sejajar.
        RectTransform columns = NewRT("Columns", screen);
        Anchor(columns, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(780f, 600f), new Vector2(0f, -300f));
        HLG(columns, 160f, TextAnchor.LowerCenter);
        Fit(columns, true, true);
        ResultColumnUI left = BuildResultColumn(columns, "WinnerColumn", AccentA, "Player A");
        ResultColumnUI right = BuildResultColumn(columns, "LoserColumn", AccentB, "Player B");

        // "[R] Play again   [Esc] Main menu"
        RectTransform prompts = NewRT("Prompts", screen);
        Anchor(prompts, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(500f, 61f), new Vector2(0f, 21f));
        HLG(prompts, 56f, TextAnchor.MiddleCenter);
        Fit(prompts, true, true);
        BuildPrompt(prompts, "R", "Play again", ControllerBadge.Kind.Confirm);
        BuildPrompt(prompts, "Esc", "Main menu", ControllerBadge.Kind.Back);

        var so = new SerializedObject(ui);
        SetRef(so, "headline", headline);
        SetRef(so, "trophyLeft", trophyL.gameObject);
        SetRef(so, "trophyRight", trophyR.gameObject);
        SetRef(so, "leftColumn", left);
        SetRef(so, "rightColumn", right);
        so.ApplyModifiedPropertiesWithoutUndo();

        screen.gameObject.SetActive(false);
        Refs["matchResultsScreen"] = ui;
    }

    static void BuildPrompt(RectTransform parent, string key, string label, ControllerBadge.Kind kind)
    {
        RectTransform group = NewRT("Prompt " + key, parent);
        HLG(group, 12f, TextAnchor.MiddleCenter);
        RectTransform cap = BuildKeycap(group, key);
        AddDevicePair(group, cap.gameObject, kind);
        NewText("Label", group, label, 30, Color.white, TextAlignmentOptions.Left);
    }

    static ResultColumnUI BuildResultColumn(RectTransform columns, string name, Color accent, string nickname)
    {
        RectTransform column = NewRT(name, columns);
        VLG(column, 24f, TextAnchor.UpperCenter);
        var group = column.gameObject.AddComponent<CanvasGroup>();

        // Area potret: lingkaran di atas, plat nama menempel di tepi bawah lingkaran.
        RectTransform area = NewRT("PortraitArea", column);
        VerticalLayoutGroup areaLayout = VLG(area, 0f, TextAnchor.UpperCenter);
        areaLayout.childForceExpandWidth = false;
        Elem(area, 260f, 294f);

        RectTransform discBox = NewRT("Portrait", area);
        Elem(discBox, 260f, 260f);
        Image disc = BuildDisc(discBox, accent);
        Image face = NewImage("Face", discBox, null, Color.white, false);
        face.preserveAspect = true;
        face.enabled = false;
        face.rectTransform.anchorMin = new Vector2(0.03f, 0.03f);
        face.rectTransform.anchorMax = new Vector2(0.97f, 0.97f);
        face.rectTransform.offsetMin = face.rectTransform.offsetMax = Vector2.zero;

        RectTransform tag = NewRT("NameTag", area);
        IgnoreLayout(tag.gameObject);
        Anchor(tag, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(180f, 61f), Vector2.zero);
        Image tagBg = NewImage("Bg", tag, "ui_badge", accent, true, stretch: true);
        IgnoreLayout(tagBg.gameObject);
        HLG(tag, 8f, TextAnchor.MiddleCenter, new RectOffset(24, 24, 10, 14));
        Fit(tag, true, true);
        TextMeshProUGUI nick = NewText("Text", tag, nickname, 26, Ink, TextAlignmentOptions.Center);

        // Kartu skor
        RectTransform card = NewRT("ScoreCard", column);
        NewImage("Bg", card, "ui_panel_hud", Color.white, true, stretch: true);
        VerticalLayoutGroup cardLayout = VLG(card, 4f, TextAnchor.UpperCenter, new RectOffset(37, 37, 27, 39));
        cardLayout.childForceExpandWidth = false;

        RectTransform rounds = NewRT("Rounds", card);
        HLG(rounds, 6f, TextAnchor.LowerCenter);
        TextMeshProUGUI count = NewText("Count", rounds, "0", 84, Ink, TextAlignmentOptions.Left);
        TextMeshProUGUI roundsLabel = NewText("Label", rounds, "rounds", 26, Secondary, TextAlignmentOptions.Left);

        RectTransform best = NewRT("BestFinish", card);
        HLG(best, 8f, TextAnchor.MiddleCenter);
        Elem(NewImage("Icon", best, "ui_icon_timer", Secondary, false), 26f, 26f);
        TextMeshProUGUI bestText = NewText("Text", best, "Best finish 0:00.0", 24, Secondary, TextAlignmentOptions.Left);

        var ui = column.gameObject.AddComponent<ResultColumnUI>();
        var so = new SerializedObject(ui);
        SetRef(so, "portraitArea", area.GetComponent<LayoutElement>());
        SetRef(so, "discBox", discBox.GetComponent<LayoutElement>());
        SetRef(so, "portraitDisc", disc);
        SetRef(so, "portrait", face);
        SetRef(so, "nickname", nick);
        SetRefs(so, "accentTargets", tagBg);
        SetRef(so, "roundsCount", count);
        SetRef(so, "roundsLabel", roundsLabel);
        SetRef(so, "bestFinishRow", best.gameObject);
        SetRef(so, "bestFinishText", bestText);
        SetRef(so, "group", group);
        so.ApplyModifiedPropertiesWithoutUndo();
        return ui;
    }

    // ================================================================
    // Pause Menu (Figma 11:640)
    // ================================================================

    static void BuildPauseMenu(Transform root)
    {
        Image bg = NewImage("PausePanel", root, null, new Color(Night.r, Night.g, Night.b, 0.7f), false, stretch: true);
        bg.raycastTarget = true; // memblokir klik ke HUD di belakang
        RectTransform screen = bg.rectTransform;
        var ui = screen.gameObject.AddComponent<PauseMenuUI>();

        // Modal 640 di tengah: tepi 6 + padding 64/44/52 dari Figma, bawah ditambah bayangan 12.
        RectTransform modal = NewRT("Modal", screen);
        Anchor(modal, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(640f, 600f), Vector2.zero);
        NewImage("Bg", modal, "ui_panel_modal", Color.white, true, stretch: true);
        VerticalLayoutGroup vlg = VLG(modal, 22f, TextAnchor.UpperCenter, new RectOffset(70, 70, 50, 64));
        vlg.childForceExpandWidth = true;
        Fit(modal, false, true);

        NewText("Title", modal, "Paused", 96, Ink, TextAlignmentOptions.Center, display: true);

        Button resume = BuildPauseButton(modal, "Btn_Resume", "Resume", Success);
        Button restart = BuildPauseButton(modal, "Btn_Restart", "Restart Match", Color.white);
        Button howTo = BuildPauseButton(modal, "Btn_HowToPlay", "How to Play", Color.white);
        Button settings = BuildPauseButton(modal, "Btn_Settings", "Settings", Color.white);
        Button menu = BuildPauseButton(modal, "Btn_MainMenu", "Main Menu", Color.white);

        RectTransform hint = NewRT("KeyHint", modal);
        HLG(hint, 8f, TextAnchor.MiddleCenter);
        RectTransform escCap = BuildKeycap(hint, "Esc");
        AddDevicePair(hint, escCap.gameObject, ControllerBadge.Kind.Back);
        NewText("Label", hint, "Resume", 26, Ink, TextAlignmentOptions.Left);

        var so = new SerializedObject(ui);
        SetRef(so, "resumeButton", resume);
        SetRef(so, "restartButton", restart);
        SetRef(so, "howToButton", howTo);
        SetRef(so, "settingsButton", settings);
        SetRef(so, "mainMenuButton", menu);
        so.ApplyModifiedPropertiesWithoutUndo();

        screen.gameObject.SetActive(false);
        Refs["pauseMenu"] = ui;
    }

    // Tombol ui_button: warna dasar di Image, sorotan lewat tint Button (sedikit lebih gelap saat terpilih).
    static Button BuildPauseButton(RectTransform parent, string name, string label, Color color)
    {
        Image img = NewImage(name, parent, "ui_button", color, true);
        img.raycastTarget = true;
        Elem(img, -1f, 86f);

        var button = img.gameObject.AddComponent<Button>();
        button.targetGraphic = img;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        ColorBlock c = ColorBlock.defaultColorBlock;
        c.normalColor = Color.white;
        c.highlightedColor = new Color(0.95f, 0.95f, 0.95f);
        c.selectedColor = new Color(0.82f, 0.82f, 0.82f);
        c.pressedColor = new Color(0.7f, 0.7f, 0.7f);
        c.disabledColor = new Color(0.74f, 0.7f, 0.79f, 0.8f);
        button.colors = c;

        TextMeshProUGUI text = NewText("Label", img.transform, label, 34, Ink, TextAlignmentOptions.Center);
        Stretch(text.rectTransform);
        text.rectTransform.offsetMin = new Vector2(0f, 8f);
        return button;
    }

    // ================================================================
    // Pemasangan referensi komponen layar
    // ================================================================

    static void SetRef(SerializedObject so, string field, Object value)
    {
        SerializedProperty p = so.FindProperty(field);
        if (p == null) { Debug.LogWarning("Field '" + field + "' tidak ditemukan di " + so.targetObject.GetType().Name); return; }
        p.objectReferenceValue = value;
    }

    static void SetRefs(SerializedObject so, string field, params Object[] values)
    {
        SerializedProperty p = so.FindProperty(field);
        if (p == null) { Debug.LogWarning("Field '" + field + "' tidak ditemukan di " + so.targetObject.GetType().Name); return; }
        p.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++)
            p.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
    }

    // Pasangkan keycap keyboard dengan lencana controller (hijau OK / merah BACK) di sebelahnya; DeviceHint memilih salah satu.
    internal static void AddDevicePair(Transform group, GameObject keyboardCap, ControllerBadge.Kind kind)
    {
        ControllerBadge badge = ControllerBadge.Create(group, kind);
        badge.transform.SetSiblingIndex(keyboardCap.transform.GetSiblingIndex() + 1);
        var hint = group.gameObject.AddComponent<DeviceHint>();
        var so = new SerializedObject(hint);
        SetRef(so, "keyboardHint", keyboardCap);
        SetRef(so, "controllerHint", badge.gameObject);
        so.ApplyModifiedPropertiesWithoutUndo();
    }
}
