using UnityEngine;

[CreateAssetMenu(fileName = "ControlProfile", menuName = "Maze Rivals/Control Profile")]
public class ControlProfile : ScriptableObject
{
    [Header("Sensitivity")]
    [Range(0.1f, 5f)]
    public float sensitivity = 1f;

    [Header("Deadzone (tambahan di atas base)")]
    [Range(0f, 0.5f)]
    public float deadzone = 0f;

    [Header("Smoothing")]
    [Range(0f, 0.95f)]
    [Tooltip("0 = tanpa smoothing, 0.9 = sangat halus")]
    public float smoothing = 0f;

    [Header("Invert")]
    public bool invertX = false;
    public bool invertY = false;

    public Vector2 Apply(Vector2 input)
    {
        float x = input.x;
        float y = input.y;

        if (Mathf.Abs(x) < deadzone) x = 0f;
        else x = Mathf.Sign(x) * (Mathf.Abs(x) - deadzone) / (1f - deadzone);

        if (Mathf.Abs(y) < deadzone) y = 0f;
        else y = Mathf.Sign(y) * (Mathf.Abs(y) - deadzone) / (1f - deadzone);

        x *= sensitivity;
        y *= sensitivity;

        if (invertX) x = -x;
        if (invertY) y = -y;

        return new Vector2(
            Mathf.Clamp(x, -1f, 1f),
            Mathf.Clamp(y, -1f, 1f)
        );
    }
}
