using UnityEngine;

// Pengganti RoundManager di scene uji: membuat dunia 2D, memasang bola, dan respawn saat jatuh.
public class TestBallRespawn : MonoBehaviour
{
    [SerializeField] BallController ballController;
    [SerializeField] TableSurface surface;
    [SerializeField] GameConfig config;
    [SerializeField] Vector2 startPlane;

    void Start()
    {
        var world = Plane2DWorld.Create(surface, config, ballController.Radius);
        ballController.BindLevel(surface, world, null);
        ballController.ResetTo(startPlane);
    }

    void Update()
    {
        if (ballController.State == BallState.Falling && ballController.transform.position.y < 2f)
            ballController.ResetTo(startPlane);
    }
}
