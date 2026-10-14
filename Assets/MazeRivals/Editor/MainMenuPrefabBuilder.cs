using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

// Membuat MainMenu_Canvas.prefab (Home, Cat Select, Level Select) SEKALI dengan layout dasar.
// Setelah ada, prefab tidak pernah ditimpa: edit tampilannya langsung di prefab.
public static class MainMenuPrefabBuilder
{
    public const string PrefabPath = "Assets/MazeRivals/Prefabs/MainMenu_Canvas.prefab";
    const string SpriteDir = "Assets/2D/tamiauw-ui-png-v1/1x/";

    static readonly Color Ink = new Color32(0x2B, 0x1E, 0x3F, 0xFF);
    static readonly Color Cream = new Color32(0xFF, 0xF6, 0xE5, 0xFF);
    static readonly Color Yellow = new Color32(0xFF, 0xD2, 0x3F, 0xFF);

    public static GameObject EnsurePrefab()
    {
        GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        if (existing != null) return existing;

        if (!System.IO.Directory.Exists("Assets/MazeRivals/Prefabs"))
            System.IO.Directory.CreateDirectory("Assets/MazeRivals/Prefabs");

        GameObject root = BuildCanvas();
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        Object.DestroyImmediate(root);
        Debug.Log("Prefab menu dibuat di " + PrefabPath + ". Edit prefab ini sesukamu; builder tidak akan menimpanya.");
        return prefab;
    }

    static GameObject BuildCanvas()
    {
        var root = new GameObject("MainMenu_Canvas", typeof(RectTransform));
        var canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;
        var scaler = root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        root.AddComponent<GraphicRaycaster>();

        Image bg = NewImage("Background", root.transform, LoadSprite("ui_bg_menu"), Color.white, Image.Type.Simple);
        Stretch(bg.rectTransform);

        var flow = root.AddComponent<MainMenuFlow>();
        HomeScreenUI home = BuildHome(root.transform);
        CatSelectUI cats = BuildCatSelect(root.transform);
        LevelSelectUI levels = BuildLevelSelect(root.transform);

        Assign(flow, "home", home);
        Assign(flow, "catSelect", cats);
        Assign(flow, "levelSelect", levels);
        return root;
    }

    // ================================================================
    // Home
    // ================================================================

    static HomeScreenUI BuildHome(Transform parent)
    {
        RectTransform screen = NewScreen("Screen_Home", parent);
        var ui = screen.gameObject.AddComponent<HomeScreenUI>();

        Title(screen, "TAMIAUW", 180, -260f);

        RectTransform list = NewRect("Buttons", screen);
        list.anchorMin = list.anchorMax = list.pivot = new Vector2(0.5f, 0.5f);
        list.sizeDelta = new Vector2(520, 360);
        list.anchoredPosition = new Vector2(0, -110);
        var layout = list.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.spacing = 22;
        layout.childAlignment = TextAnchor.UpperCenter;
        layout.childControlWidth = layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        Button play = NewButton("Btn_Play", list, "Play", Yellow, 124, 56);
        Button settings = NewButton("Btn_Settings", list, "Settings", Color.white, 89, 40);
        Button quit = NewButton("Btn_Quit", list, "Quit", Color.white, 89, 40);

        Hint(screen, "Arrows / W S / Joystick: select     Enter / Space / Skill: confirm");

        Assign(ui, "playButton", play);
        Assign(ui, "settingsButton", settings);
        Assign(ui, "quitButton", quit);
        return ui;
    }

    // ================================================================
    // Cat Select
    // ================================================================

    static CatSelectUI BuildCatSelect(Transform parent)
    {
        RectTransform screen = NewScreen("Screen_CatSelect", parent);
        var ui = screen.gameObject.AddComponent<CatSelectUI>();

        Title(screen, "Choose your cat", 110, -130f);
        TMP_Text sub = NewText("Subtitle", screen, "Each player picks a different cat. Roles swap every round, your cat stays.", 30, Color.white);
        Place(sub.rectTransform, new Vector2(0.5f, 1f), new Vector2(1500, 50), new Vector2(0, -235));

        RectTransform row = CardRow("Cards", screen, 40, -40f);

        // Kartu contoh
        RectTransform card = NewRect("CatCard_Template", row);
        card.sizeDelta = new Vector2(380, 428);
        card.gameObject.AddComponent<LayoutElement>().preferredWidth = 380;
        var cardUI = card.gameObject.AddComponent<CatCardUI>();

        Image highlight = NewImage("Highlight", card, LoadSprite("ui_card_level"), Color.white, Image.Type.Sliced);
        Stretch(highlight.rectTransform, -12f);
        Image frame = NewImage("Frame", card, LoadSprite("ui_card_level"), Color.white, Image.Type.Sliced);
        Stretch(frame.rectTransform);

        Image disc = NewImage("PortraitDisc", card, LoadSprite("ui_skill_frame"), Color.white, Image.Type.Simple);
        Place(disc.rectTransform, new Vector2(0.5f, 1f), new Vector2(230, 230), new Vector2(0, -150));
        Image portrait = NewImage("Portrait", card, null, Color.white, Image.Type.Simple);
        portrait.preserveAspect = true;
        Place(portrait.rectTransform, new Vector2(0.5f, 1f), new Vector2(230, 230), new Vector2(0, -150));

        TMP_Text name = NewText("Name", card, "Cat", 64, Ink);
        Place(name.rectTransform, new Vector2(0.5f, 0f), new Vector2(340, 80), new Vector2(0, 140));

        Image badge = NewImage("Status", card, LoadSprite("ui_badge"), Color.white, Image.Type.Sliced);
        Place(badge.rectTransform, new Vector2(0.5f, 0f), new Vector2(230, 56), new Vector2(0, 66));
        TMP_Text status = NewText("Text", badge.rectTransform, "Available", 26, Ink);
        Stretch(status.rectTransform);

        Assign(cardUI, "portrait", portrait);
        Assign(cardUI, "portraitDisc", disc);
        Assign(cardUI, "nameText", name);
        Assign(cardUI, "statusBackground", badge);
        Assign(cardUI, "statusText", status);
        Assign(cardUI, "highlight", highlight);
        card.gameObject.SetActive(false);

        Hint(screen, "PLAYER 1: A / D pick, Q confirm     PLAYER 2: ← / → pick, Right Shift confirm     " +
                     "Controller: joystick, skill button     Esc: back");

        Assign(ui, "cardContainer", row);
        Assign(ui, "cardTemplate", cardUI);
        return ui;
    }

    // ================================================================
    // Level Select
    // ================================================================

    static LevelSelectUI BuildLevelSelect(Transform parent)
    {
        RectTransform screen = NewScreen("Screen_LevelSelect", parent);
        var ui = screen.gameObject.AddComponent<LevelSelectUI>();

        Title(screen, "Choose a level", 110, -130f);
        RectTransform row = CardRow("Levels", screen, 36, -20f);

        RectTransform card = NewRect("LevelCard_Template", row);
        card.sizeDelta = new Vector2(380, 300);
        card.gameObject.AddComponent<LayoutElement>().preferredWidth = 380;
        var cardUI = card.gameObject.AddComponent<LevelCardUI>();

        Image frame = NewImage("Frame", card, LoadSprite("ui_card_level"), Color.white, Image.Type.Sliced);
        Stretch(frame.rectTransform);
        var button = card.gameObject.AddComponent<Button>();
        button.targetGraphic = frame;
        button.colors = ButtonColors();

        Image thumb = NewImage("Thumbnail", card, LoadSprite("ui_mask_thumb"), new Color(0.9f, 0.85f, 0.8f), Image.Type.Sliced);
        Place(thumb.rectTransform, new Vector2(0.5f, 1f), new Vector2(320, 130), new Vector2(0, -95));

        TMP_Text name = NewText("Name", card, "Level", 44, Ink);
        Place(name.rectTransform, new Vector2(0.5f, 0f), new Vector2(340, 60), new Vector2(0, 92));
        TMP_Text info = NewText("Info", card, "90 s per round", 24, new Color32(0x6F, 0x5F, 0x86, 0xFF));
        Place(info.rectTransform, new Vector2(0.5f, 0f), new Vector2(340, 36), new Vector2(0, 46));

        Assign(cardUI, "button", button);
        Assign(cardUI, "nameText", name);
        Assign(cardUI, "infoText", info);
        Assign(cardUI, "thumbnail", thumb);
        card.gameObject.SetActive(false);

        Hint(screen, "Arrows / A D / Joystick: select     Enter / Skill: play     Esc / joystick press: back");

        Assign(ui, "cardContainer", row);
        Assign(ui, "cardTemplate", cardUI);
        return ui;
    }

    // ================================================================
    // Helpers
    // ================================================================

    static Sprite LoadSprite(string name) => AssetDatabase.LoadAssetAtPath<Sprite>(SpriteDir + name + ".png");

    static RectTransform NewRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    static RectTransform NewScreen(string name, Transform parent)
    {
        RectTransform rt = NewRect(name, parent);
        Stretch(rt);
        return rt;
    }

    static Image NewImage(string name, Transform parent, Sprite sprite, Color color, Image.Type type)
    {
        RectTransform rt = NewRect(name, parent);
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        img.type = sprite != null ? type : Image.Type.Simple;
        img.raycastTarget = false;
        return img;
    }

    static TMP_Text NewText(string name, Transform parent, string text, float size, Color color)
    {
        RectTransform rt = NewRect(name, parent);
        var tmp = rt.gameObject.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = size;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = color;
        tmp.raycastTarget = false;
        UIFonts.ApplyBody(tmp);
        return tmp;
    }

    static void Title(RectTransform screen, string text, float size, float y)
    {
        TMP_Text t = NewText("Title", screen, text, size, Color.white);
        UIFonts.ApplyDisplay(t);
        Place(t.rectTransform, new Vector2(0.5f, 1f), new Vector2(1600, size * 1.4f), new Vector2(0, y));
    }

    static void Hint(RectTransform screen, string text)
    {
        TMP_Text t = NewText("Hint", screen, text, 26, Color.white);
        t.fontStyle = FontStyles.Normal;
        Place(t.rectTransform, new Vector2(0.5f, 0f), new Vector2(1800, 50), new Vector2(0, 70));
    }

    static RectTransform CardRow(string name, RectTransform screen, float spacing, float y)
    {
        RectTransform row = NewRect(name, screen);
        row.anchorMin = row.anchorMax = row.pivot = new Vector2(0.5f, 0.5f);
        row.sizeDelta = new Vector2(1700, 460);
        row.anchoredPosition = new Vector2(0, y);
        var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = spacing;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = layout.childControlHeight = false;
        layout.childForceExpandWidth = layout.childForceExpandHeight = false;
        return row;
    }

    static Button NewButton(string name, Transform parent, string label, Color color, float height, float fontSize)
    {
        Image img = NewImage(name, parent, LoadSprite("ui_button"), color, Image.Type.Sliced);
        img.raycastTarget = true;
        img.gameObject.AddComponent<LayoutElement>().preferredHeight = height;
        var button = img.gameObject.AddComponent<Button>();
        button.targetGraphic = img;
        button.colors = ButtonColors();
        button.navigation = new Navigation { mode = Navigation.Mode.None };

        TMP_Text text = NewText("Label", img.transform, label, fontSize, Ink);
        Stretch(text.rectTransform);
        text.rectTransform.offsetMin = new Vector2(0, 8);
        return button;
    }

    static ColorBlock ButtonColors()
    {
        ColorBlock c = ColorBlock.defaultColorBlock;
        c.normalColor = Color.white;
        c.highlightedColor = new Color(1f, 0.93f, 0.8f);
        c.selectedColor = new Color(1f, 0.82f, 0.45f);
        c.pressedColor = new Color(0.85f, 0.75f, 0.6f);
        c.disabledColor = new Color(0.74f, 0.7f, 0.79f, 0.8f);
        return c;
    }

    static void Stretch(RectTransform rt, float inset = 0f)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(inset, inset);
        rt.offsetMax = new Vector2(-inset, -inset);
    }

    static void Place(RectTransform rt, Vector2 anchor, Vector2 size, Vector2 position)
    {
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = size;
        rt.anchoredPosition = position;
    }

    static void Assign(Object target, string field, Object value)
    {
        var so = new SerializedObject(target);
        SerializedProperty prop = so.FindProperty(field);
        if (prop == null)
        {
            Debug.LogWarning("Field '" + field + "' tidak ditemukan di " + target.GetType().Name);
            return;
        }
        prop.objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }
}
