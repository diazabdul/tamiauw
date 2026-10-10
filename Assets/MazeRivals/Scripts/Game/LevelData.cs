using UnityEngine;
using Eflatun.SceneReference;

[CreateAssetMenu(fileName = "LevelData", menuName = "Maze Rivals/Level Data")]
public class LevelData : ScriptableObject
{
    public string levelName = "Level";
    public SceneReference scene;
    public Vector3 ballSpawnPosition = new Vector3(10.62f, 6.5f, 0);
    [TextArea] public string description;

    [Header("Meja")]
    [Tooltip("Sudut maksimal miring depan-belakang (rotasi sumbu X).")]
    [Range(0f, 30f)] public float maxPitch = 12f;
    [Tooltip("Sudut maksimal miring kiri-kanan (rotasi sumbu Z).")]
    [Range(0f, 30f)] public float maxRoll = 12f;
}
