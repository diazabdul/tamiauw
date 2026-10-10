using UnityEngine;
using UnityEngine.SceneManagement;
using Eflatun.SceneReference;

public class BootstrapChecker : MonoBehaviour
{
    [SerializeField] SceneReference bootstrapperScene;

    void Awake()
    {
        if (GameSceneLoader.Instance != null)
        {
            Destroy(gameObject);
            return;
        }

        GameSceneLoader.PendingScene = SceneManager.GetActiveScene().name;

        if (bootstrapperScene != null && bootstrapperScene.State == SceneReferenceState.Regular)
            SceneManager.LoadScene(bootstrapperScene.Name);
        else
            SceneManager.LoadScene("Bootstrapper");
    }
}
