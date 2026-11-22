using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

// Menambahkan petunjuk kontrol otomatis ke MainMenu_Canvas.prefab yang SUDAH ada. Petunjuk berganti mengikuti
// perangkat Player 1 (keyboard atau controller Arduino). Aman dijalankan berulang.
public static class MenuHintBuilder
{
    const string SpriteDir = "Assets/2D/tamiauw-ui-png-v1/1x/";
    static readonly Color Ink = new Color32(0x2B, 0x1E, 0x3F, 0xFF);

    [MenuItem("Tools/Maze Rivals/Tambah Hint Otomatis (Keyboard/Controller) ke Main Menu Prefab", priority = 69)]
    public static void Upgrade()
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(MainMenuPrefabBuilder.PrefabPath) == null)
        {
            Debug.LogWarning("MainMenu_Canvas.prefab belum ada. Jalankan builder menu dulu.");
            return;
        }

        GameObject root = PrefabUtility.LoadPrefabContents(MainMenuPrefabBuilder.PrefabPath);
        try
        {
            bool changed = false;
            changed |= TextHint(root, "Screen_Home",
                "Arrows / W S: select     Enter / Space: confirm",
                "Joystick: select     Skill button: confirm");
            changed |= TextHint(root, "Screen_LevelSelect",
                "Arrows / A D: select     Enter: play     Esc: back",
                "Joystick: select     Skill button: play     Joystick press: back");
            changed |= TextHint(root, "Screen_TutorialSelect",
                "Arrows / A D: select     Enter: watch     Esc: back",
                "Joystick: select     Skill button: watch     Joystick press: back");
            changed |= HomeControllerPill(root);

            if (changed)
            {
                PrefabUtility.SaveAsPrefabAsset(root, MainMenuPrefabBuilder.PrefabPath);
                Debug.Log("Prefab menu diperbarui: petunjuk kontrol berganti otomatis (keyboard / controller).");
            }
            else Debug.Log("Prefab menu sudah punya petunjuk otomatis. Tidak ada yang diubah.");
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    // Teks "Hint" di layar jadi DeviceHintText dengan dua isi.
    static bool TextHint(GameObject root, string screenName, string keyboard, string controller)
    {
        Transform screen = root.transform.Find(screenName);
        Transform hint = screen != null ? screen.Find("Hint") : null;
        var text = hint != null ? hint.GetComponent<TMP_Text>() : null;
        if (text == null || hint.GetComponent<DeviceHintText>() != null) return false;

        var dh = hint.gameObject.AddComponent<DeviceHintText>();
        var so = new SerializedObject(dh);
        so.FindProperty("keyboardText").stringValue = keyboard;
        so.FindProperty("controllerText").stringValue = controller;
        so.ApplyModifiedPropertiesWithoutUndo();
        return true;
    }

    // Pil petunjuk controller untuk Home: [joystick] to move | [tombol skill] to select. Pil keyboard tetap gambar lama.
    static bool HomeControllerPill(GameObject root)
    {
        Transform home = root.transform.Find("Screen_Home");
        if (home == null || home.Find("Hint_Controller") != null) return false;

        var pill = NewRect("Hint_Controller", home);
        pill.anchorMin = pill.anchorMax = new Vector2(0.5f, 0f);
        pill.pivot = new Vector2(0.5f, 0.5f);
        pill.sizeDelta = new Vector2(700f, 76f);
        pill.anchoredPosition = new Vector2(0f, 70f);

        var bg = pill.gameObject.AddComponent<Image>();
        bg.sprite = Load("ui_button");
        bg.type = bg.sprite != null ? Image.Type.Sliced : Image.Type.Simple;
        bg.color = Color.white;
        bg.raycastTarget = false;

        var hlg = pill.gameObject.AddComponent<HorizontalLayoutGroup>();
        hlg.spacing = 14f;
        hlg.padding = new RectOffset(30, 30, 8, 8);
        hlg.childAlignment = TextAnchor.MiddleCenter;
        hlg.childControlWidth = hlg.childControlHeight = true;
        hlg.childForceExpandWidth = hlg.childForceExpandHeight = false;
        var fit = pill.gameObject.AddComponent<ContentSizeFitter>();
        fit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        fit.verticalFit = ContentSizeFitter.FitMode.Unconstrained;

        Keycap(pill, "Key_Joystick", "ui_icon_joystick");
        Label(pill, "to move");
        Label(pill, "|");
        Keycap(pill, "Key_Skill", "ui_icon_skill_button");
        Label(pill, "to select");

        var dh = home.gameObject.AddComponent<DeviceHint>();
        var so = new SerializedObject(dh);
        so.FindProperty("controllerHint").objectReferenceValue = pill.gameObject;
        so.ApplyModifiedPropertiesWithoutUndo();
        pill.gameObject.SetActive(false);
        return true;
    }

    static void Keycap(Transform parent, string name, string iconSprite)
    {
        var cap = NewRect(name, parent);
        var img = cap.gameObject.AddComponent<Image>();
        img.sprite = Load("ui_keycap");
        img.type = img.sprite != null ? Image.Type.Sliced : Image.Type.Simple;
        img.raycastTarget = false;
        var le = cap.gameObject.AddComponent<LayoutElement>();
        le.preferredWidth = 64f;
        le.preferredHeight = 58f;

        var icon = NewRect("Icon", cap);
        icon.anchorMin = icon.anchorMax = new Vector2(0.5f, 0.5f);
        icon.sizeDelta = new Vector2(38f, 38f);
        var ii = icon.gameObject.AddComponent<Image>();
        ii.sprite = Load(iconSprite);
        ii.raycastTarget = false;
        ii.preserveAspect = true;
    }

    static void Label(Transform parent, string text)
    {
        var rt = NewRect("Label", parent);
        var tmp = rt.gameObject.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = 28;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Ink;
        tmp.raycastTarget = false;
        UIFonts.ApplyBody(tmp);
    }

    static RectTransform NewRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    static Sprite Load(string name) => AssetDatabase.LoadAssetAtPath<Sprite>(SpriteDir + name + ".png");
}
