using UnityEngine;

public class GameBootstrap : MonoBehaviour
{
    [SerializeField] InputProvider inputProvider;
    [SerializeField] TableController tableController;
    [SerializeField] BallController ballController;
    [SerializeField] RoundManager roundManager;
}
