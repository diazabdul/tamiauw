using UnityEngine;

public enum CatExpression { Normal, Happy, Panic }

// Satu kucing yang bisa dipilih pemain. Peran (TABLE/BALL) tidak melekat ke kucing.
[CreateAssetMenu(fileName = "Cat", menuName = "Maze Rivals/Cat Definition")]
public class CatDefinition : ScriptableObject
{
    [Tooltip("ID pendek, dipakai untuk nama file potret: ui_portrait_<id>_<ekspresi>.png")]
    public string id = "jahe";
    public string displayName = "Jahe";
    [Tooltip("Warna aksen pemain yang memilih kucing ini (plat nama, chip skor, bingkai skill, warna bola).")]
    public Color accentColor = Color.white;

    [Header("Potret")]
    public Sprite portraitNormal;
    public Sprite portraitHappy;
    public Sprite portraitPanic;

    [Header("Suara")]
    [Tooltip("Diisi otomatis oleh Build Sound Bank dari sfx_cat_<id>_happy / _panic.")]
    public AudioClip voiceHappy;
    public AudioClip voicePanic;

    public Sprite Portrait(CatExpression expression)
    {
        switch (expression)
        {
            case CatExpression.Happy: return portraitHappy != null ? portraitHappy : portraitNormal;
            case CatExpression.Panic: return portraitPanic != null ? portraitPanic : portraitNormal;
            default: return portraitNormal;
        }
    }
}
