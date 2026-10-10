using UnityEngine;
using UnityEngine.UI;

public class MainMenuUI : MonoBehaviour
{
    [SerializeField] Text titleText;
    [SerializeField] Transform levelButtonContainer;
    [SerializeField] GameObject levelButtonPrefab;

    void Start()
    {
        if (GameSceneLoader.Instance == null) return;

        LevelRegistry registry = GameSceneLoader.Instance.Registry;
        if (registry == null) return;

        for (int i = 0; i < registry.Count; i++)
        {
            LevelData level = registry.GetLevel(i);
            CreateLevelButton(level, i);
        }
    }

    void CreateLevelButton(LevelData level, int index)
    {
        if (levelButtonPrefab == null || levelButtonContainer == null) return;

        GameObject btnGO = Instantiate(levelButtonPrefab, levelButtonContainer);
        btnGO.name = "Btn_" + level.levelName;

        Text btnText = btnGO.GetComponentInChildren<Text>();
        if (btnText != null)
            btnText.text = level.levelName;

        Button btn = btnGO.GetComponent<Button>();
        if (btn != null)
        {
            LevelData captured = level;
            btn.onClick.AddListener(() => OnLevelSelected(captured));
        }
    }

    void OnLevelSelected(LevelData level)
    {
        if (GameSceneLoader.Instance != null)
            GameSceneLoader.Instance.LoadLevel(level);
    }
}
