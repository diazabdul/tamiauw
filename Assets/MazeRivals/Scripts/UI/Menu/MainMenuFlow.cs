using UnityEngine;
using UnityEngine.EventSystems;

public enum MenuScreen { Home, CatSelect, LevelSelect, TutorialSelect }

// Mengatur layar di scene MainMenu: Home -> Cat Select -> Level Select -> match.
public class MainMenuFlow : MonoBehaviour
{
    [SerializeField] MenuScreenBase home;
    [SerializeField] MenuScreenBase catSelect;
    [SerializeField] MenuScreenBase levelSelect;
    [SerializeField] MenuScreenBase tutorialSelect;

    MenuScreenBase _current;

    void Start()
    {
        // Navigasi keyboard bawaan EventSystem dimatikan; navigasi menu ditangani IMenuInput (keyboard + Arduino).
        if (EventSystem.current != null) EventSystem.current.sendNavigationEvents = false;

        Sfx.Music(MusicId.Menu);

        MenuScreen start = GameSceneLoader.PendingMenuScreen;
        GameSceneLoader.PendingMenuScreen = MenuScreen.Home;
        Show(start);
    }

    public void Show(MenuScreen screen)
    {
        MenuScreenBase next = Get(screen);
        if (next == null) return;

        foreach (var s in new[] { home, catSelect, levelSelect, tutorialSelect })
            if (s != null) s.gameObject.SetActive(s == next);

        _current = next;
        _current.Enter(this);
    }

    MenuScreenBase Get(MenuScreen screen)
    {
        switch (screen)
        {
            case MenuScreen.CatSelect: return catSelect;
            case MenuScreen.LevelSelect: return levelSelect;
            case MenuScreen.TutorialSelect: return tutorialSelect;
            default: return home;
        }
    }
}

public abstract class MenuScreenBase : MonoBehaviour
{
    protected MainMenuFlow Flow { get; private set; }
    protected GameSceneLoader Loader => GameSceneLoader.Instance;

    int _enterFrame = -1;

    // Null di frame layar dibuka, supaya tombol yang membuka layar ini tidak ikut terbaca di layar baru.
    protected InputProvider Inputs => Time.frameCount == _enterFrame ? null : InputProvider.Instance;

    public void Enter(MainMenuFlow flow)
    {
        Flow = flow;
        _enterFrame = Time.frameCount;
        OnEnter();
    }

    protected abstract void OnEnter();
}
