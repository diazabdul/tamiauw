using UnityEngine;
using Eflatun.SceneReference;

// Ambience latar level (loop pelan + bunyi acak sesekali).
public enum LevelAmbience { None = 0, Kitchen = 1 }

[CreateAssetMenu(fileName = "LevelData", menuName = "Maze Rivals/Level Data")]
public class LevelData : ScriptableObject
{
    public string levelName = "Level";
    [Tooltip("Thumbnail di Level Select. Diisi otomatis oleh Tools > Maze Rivals > Level > Ambil Thumbnail Level.")]
    public Sprite thumbnail;
    [Tooltip("Rekaman loop pendek papan (2.5D) untuk preview di Level Select. Diisi oleh Tools > Maze Rivals > Level > Rekam Preview.")]
    public Sprite[] previewFrames;
    public float previewFps = 12f;
    public SceneReference scene;

    [Tooltip("Ambience latar selama level dimainkan.")]
    public LevelAmbience ambience = LevelAmbience.None;

    [Tooltip("Level uji: tidak ditampilkan di Level Select, tapi tetap bisa dimainkan lewat Play Current Scene.")]
    public bool hiddenInMenu;

    [Tooltip("Level tutorial (cutscene autopilot). Dimainkan lewat TutorialDirector, bukan sebagai match.")]
    public bool isTutorial;

    [Tooltip("Tutorial yang tampil sekali sebelum level ini: 0 = tidak ada, 1 = Basic Move, 2 = Obstacle.")]
    [Range(0, 2)] public int tutorialPart;

    // Hanya diisi saat runtime oleh Play Current Scene (level uji yang belum terdaftar). Tidak ikut tersimpan.
    [System.NonSerialized] public string sceneNameOverride;

    public string SceneName => !string.IsNullOrEmpty(sceneNameOverride) ? sceneNameOverride : scene.Name;
    public Vector3 ballSpawnPosition = new Vector3(10.62f, 6.5f, 0);
    [TextArea] public string description;

    [Tooltip("Skill Trap (meja) dan Boost (bola) aktif di level ini. Matikan untuk level perkenalan tanpa skill.")]
    public bool skillsEnabled = true;

    [Tooltip("Durasi satu ronde (detik). 0 = pakai nilai dari GameConfig.")]
    public float roundDuration = 0f;

    [Header("Meja")]
    [Tooltip("Sudut maksimal miring depan-belakang (rotasi sumbu X).")]
    [Range(0f, 30f)] public float maxPitch = 12f;
    [Tooltip("Sudut maksimal miring kiri-kanan (rotasi sumbu Z).")]
    [Range(0f, 30f)] public float maxRoll = 12f;
}
