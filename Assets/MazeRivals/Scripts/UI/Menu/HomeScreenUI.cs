using UnityEngine;
using UnityEngine.UI;

public class HomeScreenUI : MenuScreenBase
{
    [SerializeField] Button playButton;
    [SerializeField] Button settingsButton;
    [SerializeField] Button quitButton;

    readonly MenuButtonList _list = new MenuButtonList();
    Button _tutorialButton;

    void Awake()
    {
        if (playButton != null) playButton.onClick.AddListener(() => Flow.Show(MenuScreen.CatSelect));
        if (settingsButton != null) settingsButton.onClick.AddListener(() => SettingsOverlay.Open());
        if (quitButton != null) quitButton.onClick.AddListener(Quit);
    }

    // Tombol Tutorial dibuat saat runtime dengan menggandakan tombol Settings (prefab menu tidak perlu dibangun ulang).
    void EnsureTutorialButton()
    {
        if (_tutorialButton != null || settingsButton == null) return;
        _tutorialButton = Instantiate(settingsButton, settingsButton.transform.parent);
        _tutorialButton.name = "Btn_Tutorial";
        var text = _tutorialButton.GetComponentInChildren<TMPro.TMP_Text>(true);
        if (text != null) text.text = "Tutorial";
        _tutorialButton.transform.SetSiblingIndex(settingsButton.transform.GetSiblingIndex());
        _tutorialButton.onClick.RemoveAllListeners();
        _tutorialButton.onClick.AddListener(() => TutorialPickerOverlay.Open(PlayTutorial));
        _tutorialButton.gameObject.SetActive(Loader != null && Loader.Registry != null && Loader.Registry.Tutorial != null);

    }

    void PlayTutorial(int part)
    {
        LevelData tutorial = Loader != null && Loader.Registry != null ? Loader.Registry.Tutorial : null;
        if (tutorial == null || Loader.IsLoading) return;
        GameSceneLoader.AfterTutorial = null;
        GameSceneLoader.TutorialPart = part;
        GameSceneLoader.TutorialReturnScreen = MenuScreen.Home;
        Loader.LoadLevel(tutorial);
    }

    protected override void OnEnter()
    {
        EnsureTutorialButton();
        _list.Set(new[] { playButton, _tutorialButton, settingsButton, quitButton });
    }

    void Update()
    {
        if (Inputs == null || SettingsOverlay.IsOpen || Time.frameCount - SettingsOverlay.LastCloseFrame <= 1) return;
        if (TutorialPickerOverlay.IsOpen || Time.frameCount - TutorialPickerOverlay.LastCloseFrame <= 1) return;
        IMenuInput input = Inputs.MenuAny;

        _list.Step(-input.VerticalStep);
        if (input.ConfirmPressed) _list.Confirm();
    }

    static void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
