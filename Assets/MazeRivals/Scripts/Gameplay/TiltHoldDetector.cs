using UnityEngine;

// Mengukur seberapa lama meja berada dekat kemiringan maksimal. Hanya mengukur; tidak memengaruhi gerak meja.
public class TiltHoldDetector
{
    // 0 = segar, 1 = penuh (menahan di atas ambang selama tiltMaxHoldTime).
    public float Value { get; private set; }
    public bool IsHolding { get; private set; }

    public void Reset()
    {
        Value = 0f;
        IsHolding = false;
    }

    public void Tick(Vector2 tilt, float deltaTime, GameConfig config)
    {
        IsHolding = Mathf.Max(Mathf.Abs(tilt.x), Mathf.Abs(tilt.y)) >= config.tiltHoldThreshold;

        float rate = IsHolding ? 1f / config.tiltMaxHoldTime : -1f / config.tiltRecoverTime;
        Value = Mathf.Clamp01(Value + rate * deltaTime);
    }
}
