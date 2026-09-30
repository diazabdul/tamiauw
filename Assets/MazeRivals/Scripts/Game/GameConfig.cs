using UnityEngine;

[CreateAssetMenu(fileName = "GameConfig", menuName = "Maze Rivals/Game Config")]
public class GameConfig : ScriptableObject
{
    [Header("Table")]
    public float maxTiltAngle = 12f;
    public float tiltSpeed = 3f;

    [Header("Ball")]
    public float ballPushForce = 2f;
    public float ballMaxSpeed = 8f;
    public float boostForce = 10f;
    public float boostCooldown = 5f;

    [Header("Trap")]
    public float trapDuration = 2f;
    public float trapCooldown = 8f;

    [Header("Round")]
    public float roundDuration = 60f;
    public int roundsPerMatch = 4;
    public int ballLives = 3;
    public float respawnDelay = 1f;
}
