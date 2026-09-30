using UnityEngine;

public class KeyboardPlayerInput : MonoBehaviour, ITableInput, IBallInput
{
    [SerializeField] KeyCode upKey = KeyCode.W;
    [SerializeField] KeyCode downKey = KeyCode.S;
    [SerializeField] KeyCode leftKey = KeyCode.A;
    [SerializeField] KeyCode rightKey = KeyCode.D;
    [SerializeField] KeyCode skillKey = KeyCode.Q;
    [SerializeField] float tiltSpeed = 3f;

    Vector2 _currentTilt;
    Vector2 _rawInput;

    // ITableInput — gradual tilt
    public Vector2 Tilt => _currentTilt;

    // IBallInput — direct move
    public Vector2 Move => _rawInput.sqrMagnitude > 0.01f ? _rawInput.normalized : Vector2.zero;

    // shared skill key
    public bool SkillPressedThisFrame => Input.GetKeyDown(skillKey);

    void Update()
    {
        float targetX = 0f;
        float targetY = 0f;

        if (Input.GetKey(upKey)) targetY += 1f;
        if (Input.GetKey(downKey)) targetY -= 1f;
        if (Input.GetKey(leftKey)) targetX -= 1f;
        if (Input.GetKey(rightKey)) targetX += 1f;

        _rawInput = new Vector2(targetX, targetY);

        _currentTilt.x = Mathf.MoveTowards(_currentTilt.x, targetX, tiltSpeed * Time.deltaTime);
        _currentTilt.y = Mathf.MoveTowards(_currentTilt.y, targetY, tiltSpeed * Time.deltaTime);
    }
}
