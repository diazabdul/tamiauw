using System;
using UnityEngine;
using UnityEngine.UI;

// Menu jeda: Resume, Restart Match, Main Menu. Dinavigasi lewat IMenuInput (keyboard dan Arduino) atau mouse.
// Tidak bergantung pada Time.timeScale: Update tetap berjalan saat game dibekukan.
public class PauseMenuUI : MonoBehaviour
{
    [SerializeField] Button resumeButton;
    [SerializeField] Button restartButton;
    [SerializeField] Button mainMenuButton;

    [SerializeField] Button howToButton;
    [SerializeField] Button settingsButton;

    readonly MenuButtonList _list = new MenuButtonList();
    Action _onResume;
    Action _onRestart;
    Action _onMainMenu;

    public bool IsOpen => gameObject.activeSelf;

    public void Open(Action onResume, Action onRestart, Action onMainMenu)
    {
        _onResume = onResume;
        _onRestart = onRestart;
        _onMainMenu = onMainMenu;

        gameObject.SetActive(true);

        Bind(resumeButton, () => _onResume?.Invoke());
        Bind(restartButton, () => _onRestart?.Invoke());
        Bind(howToButton, () => HowToPlayOverlay.Open());
        Bind(settingsButton, () => SettingsOverlay.Open());
        Bind(mainMenuButton, () => _onMainMenu?.Invoke());

        _list.Set(new[] { resumeButton, restartButton, howToButton, settingsButton, mainMenuButton }, 0);
        Sfx.Play(SfxId.UiPauseOpen);
    }

    public void Close() => gameObject.SetActive(false);

    // Dipanggil RoundManager tiap frame saat jeda. Esc/Back = lanjut main.
    public void Tick(IMenuInput input)
    {
        if (input == null || SettingsOverlay.IsOpen || HowToPlayOverlay.IsOpen) return;
        // Tombol yang menutup overlay jangan ikut terbaca di menu ini pada frame yang sama.
        if (Time.frameCount - Mathf.Max(SettingsOverlay.LastCloseFrame, HowToPlayOverlay.LastCloseFrame) <= 1) return;

        if (input.BackPressed)
        {
            _onResume?.Invoke();
            return;
        }

        if (input.VerticalStep != 0) _list.Step(-input.VerticalStep); // atas = indeks lebih kecil
        if (input.ConfirmPressed) _list.Confirm();
    }

    static void Bind(Button button, UnityEngine.Events.UnityAction action)
    {
        if (button == null) return;
        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(action);
    }
}
