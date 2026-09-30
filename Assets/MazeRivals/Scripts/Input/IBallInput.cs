using UnityEngine;

public interface IBallInput
{
    Vector2 Move { get; }
    bool SkillPressedThisFrame { get; }
}
