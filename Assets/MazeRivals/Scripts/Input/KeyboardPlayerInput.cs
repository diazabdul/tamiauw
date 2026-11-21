using UnityEngine;

public class KeyboardPlayerInput : MonoBehaviour, ITableInput, IBallInput, IMenuInput
{
    [SerializeField] KeyCode upKey = KeyCode.W;
    [SerializeField] KeyCode downKey = KeyCode.S;
    [SerializeField] KeyCode leftKey = KeyCode.A;
    [SerializeField] KeyCode rightKey = KeyCode.D;
    [SerializeField] KeyCode skillKey = KeyCode.Q;
    [SerializeField] float tiltSpeed = 3f;

    // Tombol yang dipakai pemain ini; dibaca UI untuk petunjuk kontrol.
    public KeyCode UpKey => upKey;
    public KeyCode DownKey => downKey;
    public KeyCode LeftKey => leftKey;
    public KeyCode RightKey => rightKey;
    public KeyCode SkillKey => skillKey;

    // Pengali sensitivitas dari Settings (diatur InputProvider).
    public float SensitivityScale { get; set; } = 1f;

    Vector2 _currentTilt;
    Vector2 _rawInput;

    // ITableInput — gradual tilt
    public Vector2 Tilt => _currentTilt;

    // IBallInput — direct move
    public Vector2 Move => _rawInput.sqrMagnitude > 0.01f ? _rawInput.normalized : Vector2.zero;

    // shared skill key
    public bool SkillPressedThisFrame => Input.GetKeyDown(skillKey);

    // IMenuInput — tombol arah pemain + tombol skill sebagai konfirmasi
    public int HorizontalStep => (Input.GetKeyDown(rightKey) ? 1 : 0) - (Input.GetKeyDown(leftKey) ? 1 : 0);
    public int VerticalStep => (Input.GetKeyDown(upKey) ? 1 : 0) - (Input.GetKeyDown(downKey) ? 1 : 0);
    public bool ConfirmPressed => Input.GetKeyDown(skillKey);
    public bool BackPressed => false;

    void Update()
    {
        float targetX = 0f;
        float targetY = 0f;

        if (Input.GetKey(upKey)) targetY += 1f;
        if (Input.GetKey(downKey)) targetY -= 1f;
        if (Input.GetKey(leftKey)) targetX -= 1f;
        if (Input.GetKey(rightKey)) targetX += 1f;

        _rawInput = new Vector2(targetX, targetY);

        float step = tiltSpeed * SensitivityScale * Time.deltaTime;
        _currentTilt.x = Mathf.MoveTowards(_currentTilt.x, targetX, step);
        _currentTilt.y = Mathf.MoveTowards(_currentTilt.y, targetY, step);
    }
}
