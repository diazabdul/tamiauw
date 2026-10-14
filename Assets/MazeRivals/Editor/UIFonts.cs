using TMPro;
using UnityEditor;
using UnityEngine;

// Font UI sesuai Figma: Lilita One untuk judul dan banner, Fredoka untuk angka, label, dan teks biasa.
public static class UIFonts
{
    public const string DisplayPath = "Assets/Font/LilitaOne-Regular SDF.asset";
    public const string BodyPath = "Assets/Font/Fredoka-VariableFont_wdth,wght SDF.asset";

    public static TMP_FontAsset Display => AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(DisplayPath);
    public static TMP_FontAsset Body => AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(BodyPath);

    public static void ApplyDisplay(TMP_Text text)
    {
        TMP_FontAsset font = Display;
        if (text != null && font != null) text.font = font;
    }

    public static void ApplyBody(TMP_Text text)
    {
        TMP_FontAsset font = Body;
        if (text != null && font != null) text.font = font;
    }

    // Judul besar dan banner memakai font display; sisanya font body.
    public static bool IsDisplayText(TMP_Text text)
    {
        string n = text.name;
        return n == "Title" || n.StartsWith("Banner") || text.fontSize >= 80f;
    }
}
