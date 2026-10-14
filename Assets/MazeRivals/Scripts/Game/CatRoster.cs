using UnityEngine;

[CreateAssetMenu(fileName = "CatRoster", menuName = "Maze Rivals/Cat Roster")]
public class CatRoster : ScriptableObject
{
    public CatDefinition[] cats;

    public int Count => cats != null ? cats.Length : 0;

    public CatDefinition Get(int index)
    {
        if (cats == null || index < 0 || index >= cats.Length) return null;
        return cats[index];
    }

    public int IndexOf(CatDefinition cat)
    {
        if (cats == null || cat == null) return -1;
        return System.Array.IndexOf(cats, cat);
    }
}
