using UnityEngine;

public interface ITableInput
{
    Vector2 Tilt { get; }
    bool SkillPressedThisFrame { get; }
}
