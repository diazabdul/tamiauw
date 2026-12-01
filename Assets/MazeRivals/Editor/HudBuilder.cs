using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

// Membangun prefab HUD (GameUI_Canvas.prefab) mengikuti Figma "TAMIAUW UI Kit" (frame HUD 1920x1080).
// Panel pemain di Figma adalah auto-layout vertikal (padding 29/27, jarak 18), jadi di sini dipakai Layout Group
// dengan angka yang sama: tinggi panel, posisi bar, dan pergeseran saat hukuman otomatis seperti di Figma.
// MENIMPA prefab yang ada. Petunjuk kontrol di HUD (keycap TILT/ROLL) sengaja belum dibuat.
// Layar Swap Roles, Match Results, dan Pause Menu ada di HudBuilder.Screens.cs (bisa dibangun ulang sendiri tanpa menyentuh HUD).
public static partial class HudBuilder
{
    const string SpriteDir = "Assets/2D/tamiauw-ui-png-v1/1x/";

    static readonly Color Ink = new Color32(0x2B, 0x1E, 0x3F, 0xFF);
    static readonly Color Secondary = new Color32(0x6F, 0x5F, 0x86, 0xFF);
    static readonly Color Success = new Color32(0x2E, 0xD3, 0xA6, 0xFF);
    static readonly Color Danger = new Color32(0xFF, 0x3B, 0x3B, 0xFF);
    static readonly Color MeterNormal = new Color32(0xF4, 0xF0, 0xFA, 0xFF);
    static readonly Color LockBlue = new Color32(0x4A, 0x6C, 0xFF, 0xFF);
    static readonly Color ReverseViolet = new Color32(0xA0, 0x5B, 0xFF, 0xFF);
    static readonly Color Night = new Color32(0x1E, 0x16, 0x33, 0xFF);
    static readonly Color AccentA = new Color32(0xFF, 0x8A, 0x1F, 0xFF);
    static readonly Color AccentB = new Color32(0xFF, 0x5A, 0x8A, 0xFF);

    // Referensi yang akan dipasang ke komponen GameUI.
    static readonly Dictionary<string, Object> Refs = new Dictionary<string, Object>();
    static readonly Dictionary<string, List<Object>> RefLists = new Dictionary<string, List<Object>>();
    static int _missingSprites;

    [MenuItem("Tools/Maze Rivals/Build HUD from Figma", priority = 61)]
    public static void Run()
    {
        if (!EditorUtility.DisplayDialog("Build HUD from Figma",
            "Prefab " + SceneBuilderBootstrapper.GameUIPrefabPath + " akan DITIMPA dengan HUD baru. " +
            "Perubahan manual pada prefab itu hilang (pastikan sudah dicadangkan). Lanjutkan?", "Timpa", "Batal"))
            return;

        if (UIFonts.Body == null || UIFonts.Display == null)
        {
            EditorUtility.DisplayDialog("Font tidak ditemukan", "Pastikan font TMP ada di Assets/Font/.", "OK");
            return;
        }

        Refs.Clear();
        RefLists.Clear();
        _missingSprites = 0;

        GameObject root = BuildRoot();
        try
        {
            WireGameUI(root.GetComponent<GameUI>());
            PrefabUtility.SaveAsPrefabAsset(root, SceneBuilderBootstrapper.GameUIPrefabPath);
        }
        finally
        {
            Object.DestroyImmediate(root);
        }

        // Efek Feel (getar meja, banner, badge status) dipasang ulang ke prefab baru.
        FeedbackPlaceholderBuilder.Setup();

        AssetDatabase.SaveAssets();
        Debug.Log("HUD dibangun dari Figma di " + SceneBuilderBootstrapper.GameUIPrefabPath +
            (_missingSprites > 0 ? " | PERINGATAN: " + _missingSprites + " sprite tidak ditemukan." : "") +
            " Jalankan Rebuild Bootstrapper supaya scene memakai prefab baru.");
    }

    // ================================================================
    // Root
    // ================================================================

    static GameObject BuildRoot()
    {
        var root = new GameObject("GameUI_Canvas", typeof(RectTransform));
        var canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;   // 1920x1080 selalu muat penuh (16:10, 21:9, dll tidak terpotong)
        root.AddComponent<GraphicRaycaster>();
        root.AddComponent<GameUI>();

        BuildTopBar(root.transform);
        BuildPlayerPanel(root.transform, true);
        BuildPlayerPanel(root.transform, false);
        BuildDim(root.transform);
        BuildSwapScreen(root.transform);
        BuildMatchResultsScreen(root.transform);
        BuildPauseMenu(root.transform);

        Refs["roleIconTable"] = LoadSprite("ui_icon_table");
        Refs["roleIconBall"] = LoadSprite("ui_icon_ball");
        Refs["skillIconTrap"] = LoadSprite("ui_icon_trap");
        Refs["skillIconBoost"] = LoadSprite("ui_icon_boost");
        return root;
    }

    // ================================================================
    // Top bar (Figma 8:135: 490x170, y=28, tengah)
    // ================================================================

    static void BuildTopBar(Transform root)
    {
        RectTransform bar = NewRT("TopBar", root);
        Anchor(bar, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(490f, 170f), new Vector2(0f, -28f));
        NewImage("Panel", bar, "ui_panel_hud", Color.white, true, stretch: true);

        BuildScoreChip(bar, true);
        BuildScoreChip(bar, false);

        // round + timer: group di tengah, dua baris (flag + ROUND, timer + angka).
        RectTransform group = NewRT("RoundTimer", bar);
        Anchor(group, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(170f, 126f), new Vector2(0f, -21f));
        VLG(group, 0f, TextAnchor.UpperCenter);
        Fit(group, true, true);

        RectTransform roundRow = NewRT("RoundRow", group);
        HLG(roundRow, 8f, TextAnchor.MiddleCenter);
        Elem(NewImage("IconFlag", roundRow, "ui_icon_flag", Ink, false), 26f, 26f);
        TextMeshProUGUI round = NewText("RoundText", roundRow, "ROUND 1/4", 24, Secondary, TextAlignmentOptions.Left, spacing: 6f);
        Refs["roundText"] = round;

        RectTransform timerRow = NewRT("TimerRow", group);
        HLG(timerRow, 10f, TextAnchor.MiddleCenter);
        Elem(NewImage("IconTimer", timerRow, "ui_icon_timer", Ink, false), 44f, 44f);
        TextMeshProUGUI timer = NewText("TimerText", timerRow, "54", 80, Ink, TextAlignmentOptions.Left);
        Refs["timerText"] = timer;
    }

    static void BuildScoreChip(RectTransform bar, bool isA)
    {
        RectTransform chip = NewRT(isA ? "ScoreChipA" : "ScoreChipB", bar);
        float side = isA ? 0f : 1f;
        Anchor(chip, new Vector2(side, 1f), new Vector2(side, 1f), new Vector2(side, 1f), new Vector2(96f, 101f),
            new Vector2(isA ? 29f : -29f, -36f));

        Image bg = NewImage("Bg", chip, "ui_button", isA ? AccentA : AccentB, true, stretch: true);

        TextMeshProUGUI letter = NewText("Letter", chip, isA ? "A" : "B", 18, Ink, TextAlignmentOptions.Center, spacing: 6f);
        Anchor((RectTransform)letter.transform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, 22f), new Vector2(0f, -9.5f));

        TextMeshProUGUI number = NewText("Score", chip, "0", 52, Ink, TextAlignmentOptions.Center);
        Anchor((RectTransform)number.transform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, 63f), new Vector2(0f, -23.5f));

        Refs[isA ? "scoreAText" : "scoreBText"] = number;
        AddList(isA ? "playerAAccentTargets" : "playerBAccentTargets", bg);
    }

    // ================================================================
    // Panel pemain (Figma 8:14 / 8:72: 460 lebar, auto-layout vertikal)
    // ================================================================

    static void BuildPlayerPanel(Transform root, bool isA)
    {
        string s = isA ? "A" : "B";
        RectTransform panel = NewRT("Player" + s + "Panel", root);
        float side = isA ? 0f : 1f;
        Anchor(panel, new Vector2(side, 1f), new Vector2(side, 1f), new Vector2(side, 1f), new Vector2(460f, 524f),
            new Vector2(isA ? 32f : -32f, -32f));
        NewImage("Bg", panel, "ui_panel_hud", Color.white, true, stretch: true);

        TextAnchor align = isA ? TextAnchor.UpperLeft : TextAnchor.UpperRight;
        VerticalLayoutGroup vlg = VLG(panel, 18f, align, new RectOffset(29, 29, 27, 29));
        vlg.childForceExpandWidth = false;
        Fit(panel, false, true);

        Refs["player" + s + "Panel"] = panel.gameObject;

        BuildHeader(panel, isA, s);
        BuildTableWidget(panel, isA, s);
        BuildBallWidget(panel, isA, s);
        BuildSkill(panel, isA, s);
        BuildControlsHint(panel, isA, s);
    }

    // Petunjuk kontrol di dasar panel: A = [label][tombol], B = [tombol][label]. Jenis tombol mengikuti perangkat.
    static void BuildControlsHint(RectTransform panel, bool isA, string s)
    {
        RectTransform hint = NewRT("ControlsHint", panel);
        HLG(hint, 14f, isA ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight);

        ControlsHintUI ui = BuildMoveHint(hint, labelFirst: isA, isTable: isA);
        WireSkillKey(ui, panel.Find("Skill/Keycap").GetComponent<Keycap>());
        Refs["controlsHintPlayer" + s] = ui;
    }

    static void BuildHeader(RectTransform panel, bool isA, string s)
    {
        RectTransform header = NewRT("Header", panel);
        HLG(header, 18f, isA ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight);

        // Potret dan nama+peran: urutan terbalik di panel B.
        RectTransform portraitSlot;
        RectTransform nameRole;
        if (isA)
        {
            portraitSlot = BuildPortrait(header, s);
            nameRole = NewRT("NameRole", header);
        }
        else
        {
            nameRole = NewRT("NameRole", header);
            portraitSlot = BuildPortrait(header, s);
        }

        TextAnchor vAlign = isA ? TextAnchor.UpperLeft : TextAnchor.UpperRight;
        VLG(nameRole, 6f, vAlign);

        // Badge nickname: lebar mengikuti teks (padding 24 sesuai batas 9-slice).
        RectTransform badge = NewRT("Nickname", nameRole);
        Image badgeImg = NewImage("Bg", badge, "ui_badge", isA ? AccentA : AccentB, true, stretch: true);
        IgnoreLayout(badgeImg.gameObject);
        HLG(badge, 8f, TextAnchor.MiddleCenter, new RectOffset(24, 24, 0, 4));
        Elem(badge, -1f, 53f);
        TextMeshProUGUI nick = NewText("Text", badge, isA ? "Player A" : "Player B", 24, Ink, TextAlignmentOptions.Center);
        Refs["player" + s + "Nickname"] = nick;
        AddList("player" + s + "AccentTargets", badgeImg);

        // Label peran: ikon 45 + teks 56 (Lilita One).
        RectTransform role = NewRT("RoleLabel", nameRole);
        HLG(role, 9f, isA ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight);
        Image roleIcon = NewImage("Icon", role, isA ? "ui_icon_table" : "ui_icon_ball", Ink, false);
        Elem(roleIcon, 45f, 45f);
        TextMeshProUGUI roleText = NewText("Text", role, isA ? "TABLE" : "BALL", 56, Ink, TextAlignmentOptions.Left, display: true);
        Refs["player" + s + "RoleIcon"] = roleIcon;
        Refs["player" + s + "RoleText"] = roleText;
    }

    // Lingkaran potret 124: bingkai skill diperbesar, potret di atasnya.
    static RectTransform BuildPortrait(RectTransform header, string s)
    {
        RectTransform slot = NewRT("PortraitSlot", header);
        Elem(slot, 124f, 124f);

        // ui_skill_frame punya padding transparan 4px (lingkaran 96 dalam sprite 104x110): skala 124/96.
        const float k = 124f / 96f;
        Image disc = NewImage("PortraitDisc", slot, "ui_skill_frame", Color.white, false);
        Anchor(disc.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(104f * k, 110f * k), new Vector2(-4f * k, 4f * k));

        Image portrait = NewImage("Portrait", slot, null, Color.white, false);
        portrait.preserveAspect = true;
        portrait.enabled = false;
        Anchor(portrait.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(112f, 112f), Vector2.zero);

        Refs["player" + s + "PortraitDisc"] = disc;
        Refs["player" + s + "Portrait"] = portrait;
        return slot;
    }

    static void BuildTableWidget(RectTransform panel, bool isA, string s)
    {
        RectTransform widget = NewRT("TableWidget", panel);
        VLG(widget, 8f, isA ? TextAnchor.UpperLeft : TextAnchor.UpperRight);
        widget.gameObject.SetActive(isA); // A = meja di frame acuan
        Refs["tableWidgetPlayer" + s] = widget.gameObject;

        // Baris label: HOLD | (⚠ let go!) | badge status hukuman. Tingginya ikut badge (53) saat dihukum.
        RectTransform row = NewRT("LabelRow", widget);
        HLG(row, 10f, isA ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight);

        TextMeshProUGUI hold = NewText("HoldLabel", row, "HOLD", 20, Secondary, TextAlignmentOptions.Left, spacing: 8f);
        Refs["holdLabelPlayer" + s] = hold;

        RectTransform warning = NewRT("WarningIcon", row);
        HLG(warning, 10f, TextAnchor.MiddleLeft);
        Elem(NewImage("Icon", warning, "ui_icon_warning", new Color32(0xFF, 0xD2, 0x3F, 0xFF), false), 26f, 26f);
        NewText("Text", warning, "let go!", 20, Ink, TextAlignmentOptions.Left);
        warning.gameObject.SetActive(false);
        Refs["holdWarningIconPlayer" + s] = warning.gameObject;

        BuildStatusBadge(row, "Status_Kunci", "ui_icon_lock", "LOCKED", LockBlue);
        BuildStatusBadge(row, "Status_Reverse", "ui_icon_reverse", "REVERSED", ReverseViolet);

        // Progress bar 412x44: bingkai + isi (isi masuk 6px).
        RectTransform bar = NewRT("ProgressBar", widget);
        Elem(bar, 412f, 44f);
        NewImage("Frame", bar, "ui_bar_frame", Color.white, true, stretch: true);
        Image fill = NewImage("Fill", bar, "ui_bar_fill", MeterNormal, false, stretch: true);
        fill.rectTransform.offsetMin = new Vector2(6f, 6f);
        fill.rectTransform.offsetMax = new Vector2(-6f, -6f);
        fill.type = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Horizontal;
        fill.fillOrigin = (int)Image.OriginHorizontal.Left;
        fill.fillAmount = 0f;
        Refs["holdBarPlayer" + s] = fill;
    }

    static void BuildStatusBadge(RectTransform row, string name, string icon, string label, Color color)
    {
        RectTransform badge = NewRT(name, row);
        IgnoreLayout(NewImage("Bg", badge, "ui_badge", color, true, stretch: true).gameObject);
        HLG(badge, 8f, TextAnchor.MiddleCenter, new RectOffset(24, 24, 0, 4));
        Elem(badge, -1f, 53f);
        Elem(NewImage("Icon", badge, icon, Color.white, false), 26f, 26f);
        NewText("Text", badge, label, 24, Color.white, TextAlignmentOptions.Left);
        badge.gameObject.SetActive(false);
    }

    static void BuildBallWidget(RectTransform panel, bool isA, string s)
    {
        RectTransform widget = NewRT("BallWidget", panel);
        VLG(widget, 6f, isA ? TextAnchor.UpperLeft : TextAnchor.UpperRight);
        widget.gameObject.SetActive(!isA); // B = bola di frame acuan
        Refs["ballWidgetPlayer" + s] = widget.gameObject;

        NewText("LivesLabel", widget, "LIVES", 20, Secondary, TextAlignmentOptions.Left, spacing: 8f);

        RectTransform hearts = NewRT("Hearts", widget);
        HLG(hearts, 10f, isA ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight);
        for (int i = 1; i <= 3; i++)
        {
            RectTransform cell = NewRT("Heart " + i, hearts);
            Elem(cell, 60f, 60f);
            NewImage("Slot", cell, "ui_heart_slot", Color.white, false, stretch: true).preserveAspect = true;
            Image heart = NewImage("Heart", cell, "ui_heart", Danger, false, stretch: true);
            heart.preserveAspect = true;
            AddList("heartsPlayer" + s, heart);
        }
    }

    // Skill: A = [indikator][teks][keycap], B = cermin. Jarak 16 membuat posisi sama persis dengan Figma
    // untuk lebar teks TRAP (76) maupun BOOST (96).
    static void BuildSkill(RectTransform panel, bool isA, string s)
    {
        RectTransform skill = NewRT("Skill", panel);
        HLG(skill, 16f, isA ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight);

        RectTransform indicator = NewRT("Indicator", null);
        RectTransform text = NewRT("Text", null);
        RectTransform keycap = null;

        if (isA)
        {
            indicator.SetParent(skill, false);
            text.SetParent(skill, false);
            keycap = BuildKeycap(skill, "Q");
        }
        else
        {
            keycap = BuildKeycap(skill, "R Shift");
            text.SetParent(skill, false);
            indicator.SetParent(skill, false);
        }

        // Indikator 96x96: bingkai (sprite punya padding 4), ikon 52, cooldown radial 94.
        Elem(indicator, 96f, 96f);
        Image frame = NewImage("Frame", indicator, "ui_skill_frame", isA ? AccentA : AccentB, false);
        Anchor(frame.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(104f, 110f), new Vector2(-4f, 4f));
        Image icon = NewImage("Icon", indicator, "ui_icon_trap", Ink, false);
        icon.preserveAspect = true;
        Anchor(icon.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(52f, 52f), new Vector2(22f, -22f));
        Image cooldown = NewImage("Cooldown", indicator, "ui_skill_cooldown", new Color(Ink.r, Ink.g, Ink.b, 0.6f), false);
        cooldown.type = Image.Type.Filled;
        cooldown.fillMethod = Image.FillMethod.Radial360;
        cooldown.fillOrigin = (int)Image.Origin360.Top;
        cooldown.fillClockwise = false;
        cooldown.fillAmount = 0f;
        Anchor(cooldown.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(94f, 94f), new Vector2(1f, -1f));

        // Teks: label 30 + status 20, rata kiri (A) atau kanan (B).
        VLG(text, 0f, isA ? TextAnchor.UpperLeft : TextAnchor.UpperRight);
        TextMeshProUGUI label = NewText("Label", text, isA ? "TRAP" : "BOOST", 30, Ink, TextAlignmentOptions.Left);
        TextMeshProUGUI status = NewText("Status", text, "READY", 20, Success, TextAlignmentOptions.Left, spacing: 6f);

        Refs["skillFramePlayer" + s] = frame;
        Refs["skillIconPlayer" + s] = icon;
        Refs["skillCooldownPlayer" + s] = cooldown;
        Refs["skillLabelPlayer" + s] = label;
        Refs["skillStatusPlayer" + s] = status;
    }

    // Keycap: badan 56 tinggi, sprite 61 (bayangan 5px menjulur ke bawah), lebar mengikuti teks (padding 14).
    static RectTransform BuildKeycap(RectTransform parent, string key, int hPad = 14, string icon = null)
    {
        RectTransform wrap = NewRT("Keycap", parent);
        HLG(wrap, 0f, TextAnchor.MiddleCenter, new RectOffset(hPad, hPad, 8, 12));
        var le = wrap.gameObject.AddComponent<LayoutElement>();
        le.minWidth = 56f;
        le.minHeight = 56f;
        le.preferredHeight = 56f;

        Image bg = NewImage("Bg", wrap, "ui_keycap", Color.white, true);
        IgnoreLayout(bg.gameObject);
        Anchor(bg.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, 61f), Vector2.zero);
        bg.transform.SetAsFirstSibling();

        // Teks dan ikon sama-sama dibuat; Keycap menampilkan salah satunya saat runtime.
        TextMeshProUGUI label = NewText("Key", wrap, key ?? "", 26, Ink, TextAlignmentOptions.Center);
        Image glyph = NewImage("Icon", wrap, icon, Ink, false);
        Elem(glyph, 28f, 28f);
        label.gameObject.SetActive(icon == null);
        glyph.gameObject.SetActive(icon != null);

        var cap = wrap.gameObject.AddComponent<Keycap>();
        var so = new SerializedObject(cap);
        SetRef(so, "label", label);
        SetRef(so, "icon", glyph);
        so.ApplyModifiedPropertiesWithoutUndo();
        return wrap;
    }

    // Baris petunjuk gerak: label + grup keyboard (susunan T terbalik) + grup controller (keycap ikon + ikon controller).
    // Komponen ControlsHintUI dipasang di host. Tombol skill dihubungkan oleh pemanggil (WireSkillKey).
    static ControlsHintUI BuildMoveHint(RectTransform host, bool labelFirst, bool isTable)
    {
        TextMeshProUGUI label = null;
        if (labelFirst) label = NewText("Label", host, isTable ? "TILT" : "ROLL", 20, Secondary, TextAlignmentOptions.Left, spacing: 1.6f);

        // Keyboard: atas sendiri, lalu tiga tombol di bawahnya.
        RectTransform keyboard = NewRT("KeyboardKeys", host);
        VLG(keyboard, 6f, TextAnchor.UpperCenter);
        RectTransform topRow = NewRT("TopRow", keyboard);
        HLG(topRow, 6f, TextAnchor.MiddleCenter);
        Keycap up = BuildKeycap(topRow, "W").GetComponent<Keycap>();
        RectTransform bottomRow = NewRT("BottomRow", keyboard);
        HLG(bottomRow, 6f, TextAnchor.MiddleCenter);
        Keycap left = BuildKeycap(bottomRow, "A").GetComponent<Keycap>();
        Keycap down = BuildKeycap(bottomRow, "S").GetComponent<Keycap>();
        Keycap right = BuildKeycap(bottomRow, "D").GetComponent<Keycap>();

        // Controller: keycap berisi ikon gyro/joystick + ikon controller (urutan dicerminkan mengikuti sisi label).
        RectTransform pad = NewRT("ControllerKeys", host);
        HLG(pad, 8f, TextAnchor.MiddleCenter);
        Keycap padKey = null;
        if (labelFirst)
        {
            Elem(NewImage("Icon", pad, "ui_icon_controller", Ink, false), 36f, 36f);
            padKey = BuildKeycap(pad, null, icon: "ui_icon_gyro").GetComponent<Keycap>();
        }
        else
        {
            padKey = BuildKeycap(pad, null, icon: "ui_icon_gyro").GetComponent<Keycap>();
            Elem(NewImage("Icon", pad, "ui_icon_controller", Ink, false), 36f, 36f);
        }
        pad.gameObject.SetActive(false);

        if (!labelFirst) label = NewText("Label", host, isTable ? "TILT" : "ROLL", 20, Secondary, TextAlignmentOptions.Left, spacing: 1.6f);

        var ui = host.gameObject.AddComponent<ControlsHintUI>();
        var so = new SerializedObject(ui);
        SetRef(so, "moveLabel", label);
        SetRef(so, "keyboardGroup", keyboard.gameObject);
        SetRef(so, "keyUp", up);
        SetRef(so, "keyLeft", left);
        SetRef(so, "keyDown", down);
        SetRef(so, "keyRight", right);
        SetRef(so, "controllerGroup", pad.gameObject);
        SetRef(so, "controllerKey", padKey);
        SetRef(so, "arrowUp", LoadSprite("ui_icon_arrow_up"));
        SetRef(so, "arrowLeft", LoadSprite("ui_icon_arrow_left"));
        SetRef(so, "arrowDown", LoadSprite("ui_icon_arrow_down"));
        SetRef(so, "arrowRight", LoadSprite("ui_icon_arrow_right"));
        SetRef(so, "gyroIcon", LoadSprite("ui_icon_gyro"));
        SetRef(so, "joystickIcon", LoadSprite("ui_icon_joystick"));
        SetRef(so, "skillButtonIcon", LoadSprite("ui_icon_skill_button"));
        so.ApplyModifiedPropertiesWithoutUndo();
        return ui;
    }

    static void WireSkillKey(ControlsHintUI hint, Keycap skillKey)
    {
        var so = new SerializedObject(hint);
        SetRef(so, "skillKey", skillKey);
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // ================================================================
    // Peredupan hukuman
    // ================================================================

    static void BuildDim(Transform root)
    {
        Image dim = NewImage("DimOverlay", root, null, new Color(Night.r, Night.g, Night.b, 0f), false, stretch: true);
        dim.gameObject.SetActive(false);
        Refs["dimOverlay"] = dim;
    }

    // ================================================================
    // Pemasangan referensi
    // ================================================================

    static void WireGameUI(GameUI ui)
    {
        var so = new SerializedObject(ui);

        foreach (var kv in Refs)
        {
            SerializedProperty p = so.FindProperty(kv.Key);
            if (p == null) { Debug.LogWarning("Field GameUI '" + kv.Key + "' tidak ditemukan."); continue; }
            p.objectReferenceValue = kv.Value;
        }

        foreach (var kv in RefLists)
        {
            SerializedProperty p = so.FindProperty(kv.Key);
            if (p == null) { Debug.LogWarning("Field GameUI '" + kv.Key + "' tidak ditemukan."); continue; }
            p.arraySize = kv.Value.Count;
            for (int i = 0; i < kv.Value.Count; i++)
                p.GetArrayElementAtIndex(i).objectReferenceValue = kv.Value[i];
        }

        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void AddList(string field, Object value)
    {
        if (!RefLists.TryGetValue(field, out List<Object> list))
        {
            list = new List<Object>();
            RefLists[field] = list;
        }
        list.Add(value);
    }

    // ================================================================
    // Helper
    // ================================================================

    static Sprite LoadSprite(string name)
    {
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(SpriteDir + name + ".png");
        if (sprite == null) _missingSprites++;
        return sprite;
    }

    static RectTransform NewRT(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        if (parent != null) go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    static Image NewImage(string name, Transform parent, string sprite, Color color, bool sliced, bool stretch = false)
    {
        RectTransform rt = NewRT(name, parent);
        var img = rt.gameObject.AddComponent<Image>();
        if (sprite != null) img.sprite = LoadSprite(sprite);
        img.color = color;
        img.raycastTarget = false;
        img.type = sliced && img.sprite != null ? Image.Type.Sliced : Image.Type.Simple;
        if (sprite != null && !sliced) img.preserveAspect = false;
        if (stretch) Stretch(rt);
        return img;
    }

    static TextMeshProUGUI NewText(string name, Transform parent, string text, float size, Color color,
        TextAlignmentOptions align, bool display = false, float spacing = 0f)
    {
        RectTransform rt = NewRT(name, parent);
        var tmp = rt.gameObject.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = size;
        tmp.color = color;
        tmp.alignment = align;
        tmp.enableWordWrapping = false;
        tmp.raycastTarget = false;
        tmp.characterSpacing = spacing;
        tmp.font = display ? UIFonts.Display : UIFonts.Body;
        tmp.fontStyle = display ? FontStyles.Normal : FontStyles.Bold;
        return tmp;
    }

    static void Anchor(RectTransform rt, Vector2 min, Vector2 max, Vector2 pivot, Vector2 size, Vector2 position)
    {
        rt.anchorMin = min;
        rt.anchorMax = max;
        rt.pivot = pivot;
        rt.sizeDelta = size;
        rt.anchoredPosition = position;
    }

    static void Stretch(RectTransform rt, float inset = 0f)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(inset, inset);
        rt.offsetMax = new Vector2(-inset, -inset);
    }

    static HorizontalLayoutGroup HLG(RectTransform rt, float spacing, TextAnchor align, RectOffset padding = null)
    {
        var g = rt.gameObject.AddComponent<HorizontalLayoutGroup>();
        g.spacing = spacing;
        g.childAlignment = align;
        g.padding = padding ?? new RectOffset();
        g.childControlWidth = g.childControlHeight = true;
        g.childForceExpandWidth = g.childForceExpandHeight = false;
        return g;
    }

    static VerticalLayoutGroup VLG(RectTransform rt, float spacing, TextAnchor align, RectOffset padding = null)
    {
        var g = rt.gameObject.AddComponent<VerticalLayoutGroup>();
        g.spacing = spacing;
        g.childAlignment = align;
        g.padding = padding ?? new RectOffset();
        g.childControlWidth = g.childControlHeight = true;
        g.childForceExpandWidth = g.childForceExpandHeight = false;
        return g;
    }

    // ContentSizeFitter hanya untuk objek yang induknya BUKAN layout group yang mengatur ukurannya
    // (panel dan grup round+timer). Objek lain mendapat ukuran dari Layout Group induknya.
    static void Fit(RectTransform rt, bool horizontal, bool vertical)
    {
        var f = rt.gameObject.GetComponent<ContentSizeFitter>();
        if (f == null) f = rt.gameObject.AddComponent<ContentSizeFitter>();
        f.horizontalFit = horizontal ? ContentSizeFitter.FitMode.PreferredSize : ContentSizeFitter.FitMode.Unconstrained;
        f.verticalFit = vertical ? ContentSizeFitter.FitMode.PreferredSize : ContentSizeFitter.FitMode.Unconstrained;
    }

    static void Elem(Component c, float width, float height)
    {
        var le = c.GetComponent<LayoutElement>();
        if (le == null) le = c.gameObject.AddComponent<LayoutElement>();
        if (width >= 0f) { le.preferredWidth = width; le.minWidth = width; }
        if (height >= 0f) { le.preferredHeight = height; le.minHeight = height; }
        var rt = (RectTransform)c.transform;
        rt.sizeDelta = new Vector2(width >= 0f ? width : rt.sizeDelta.x, height >= 0f ? height : rt.sizeDelta.y);
    }

    static void IgnoreLayout(GameObject go)
    {
        var le = go.GetComponent<LayoutElement>();
        if (le == null) le = go.AddComponent<LayoutElement>();
        le.ignoreLayout = true;
    }
}
