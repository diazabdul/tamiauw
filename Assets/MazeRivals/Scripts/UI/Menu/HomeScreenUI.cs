using UnityEngine;
using UnityEngine.UI;

public class HomeScreenUI : MenuScreenBase
{
    [SerializeField] Button playButton;
    [SerializeField] Button tutorialButton;
    [SerializeField] Button settingsButton;
    [SerializeField] Button quitButton;

    readonly MenuButtonList _list = new MenuButtonList();

    void Awake()
    {
        if (playButton != null) playButton.onClick.AddListener(() => Flow.Show(MenuScreen.CatSelect));
        if (tutorialButton != null) tutorialButton.onClick.AddListener(() => Flow.Show(MenuScreen.TutorialSelect));
        if (settingsButton != null) settingsButton.onClick.AddListener(() => SettingsOverlay.Open());
        if (quitButton != null) quitButton.onClick.AddListener(Quit);
    }

    protected override void OnEnter()
    {
        // Tombol Tutorial hanya ada kalau level tutorial terdaftar di LevelRegistry.
        if (tutorialButton != null)
            tutorialButton.gameObject.SetActive(Loader != null && Loader.Registry != null && Loader.Registry.Tutorial != null);
        _list.Set(new[] { playButton, tutorialButton, settingsButton, quitButton });
    }

    void Update()
    {
        if (Inputs == null || SettingsOverlay.IsOpen || Time.frameCount - SettingsOverlay.LastCloseFrame <= 1) return;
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
