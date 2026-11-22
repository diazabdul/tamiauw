using UnityEngine;

[CreateAssetMenu(fileName = "LevelRegistry", menuName = "Maze Rivals/Level Registry")]
public class LevelRegistry : ScriptableObject
{
    public LevelData[] levels;

    public LevelData GetLevel(int index)
    {
        if (levels == null || index < 0 || index >= levels.Length) return null;
        return levels[index];
    }

    public LevelData Tutorial
    {
        get
        {
            if (levels == null) return null;
            foreach (var l in levels) if (l != null && l.isTutorial) return l;
            return null;
        }
    }

    public int Count => levels != null ? levels.Length : 0;

    public LevelData FindBySceneName(string sceneName)
    {
        if (levels == null) return null;
        foreach (var level in levels)
        {
            if (level != null && level.scene != null
                && level.scene.State != Eflatun.SceneReference.SceneReferenceState.Unsafe
                && level.scene.Name == sceneName)
                return level;
        }
        return null;
    }
}
