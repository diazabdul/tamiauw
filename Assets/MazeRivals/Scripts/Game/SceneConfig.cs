using UnityEngine;
using Eflatun.SceneReference;

[CreateAssetMenu(fileName = "SceneConfig", menuName = "Maze Rivals/Scene Config")]
public class SceneConfig : ScriptableObject
{
    [Header("Scene Utama")]
    public SceneReference bootstrapperScene;
    public SceneReference mainMenuScene;
}
