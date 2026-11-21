using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Pemilihan level oleh pemain mana pun. Kembali ke Cat Select dengan tombol kembali.
public class LevelSelectUI : MenuScreenBase
{
    [SerializeField] Transform cardContainer;
    [Tooltip("Kartu contoh (nonaktif) yang digandakan untuk tiap level di LevelRegistry.")]
    [SerializeField] LevelCardUI cardTemplate;

    readonly List<LevelCardUI> _cards = new List<LevelCardUI>();
    readonly MenuButtonList _list = new MenuButtonList();
    bool _built;

    protected override void OnEnter()
    {
        if (!_built) BuildCards();
        var buttons = new List<Button>();
        foreach (var card in _cards) buttons.Add(card.Button);
        _list.Set(buttons);
    }

    void BuildCards()
    {
        LevelRegistry registry = Loader != null ? Loader.Registry : null;
        if (cardContainer == null || cardTemplate == null || registry == null) return;
        _built = true;

        cardTemplate.gameObject.SetActive(false);
        for (int i = 0; i < registry.Count; i++)
        {
            LevelData level = registry.GetLevel(i);
            if (level == null || level.hiddenInMenu) continue;

            LevelCardUI card = Instantiate(cardTemplate, cardContainer);
            card.name = "Level_" + level.levelName;
            card.gameObject.SetActive(true);

            float duration = level.roundDuration > 0f ? level.roundDuration : Loader.Config.roundDuration;
            card.Setup(level, duration);

            LevelData captured = level;
            card.Button.onClick.AddListener(() => Play(captured));
            _cards.Add(card);
        }
    }

    void Play(LevelData level)
    {
        if (Loader == null || Loader.IsLoading) return;

        // Pertama kali masuk level yang punya tutorial (1-2 Basic Move, 3-4 Obstacle): tonton dulu, lalu level dimuat otomatis.
        LevelData tutorial = Loader.Registry != null ? Loader.Registry.Tutorial : null;
        if (tutorial != null && level.tutorialPart > 0 && !GameSettings.TutorialSeen(level.tutorialPart))
        {
            GameSceneLoader.AfterTutorial = level;
            GameSceneLoader.TutorialPart = level.tutorialPart;
            GameSceneLoader.TutorialReturnScreen = MenuScreen.LevelSelect;
            Loader.LoadLevel(tutorial);
            return;
        }
        Loader.LoadLevel(level);
    }

    void Update()
    {
        if (Inputs == null) return;
        IMenuInput input = Inputs.MenuAny;

        if (input.BackPressed)
        {
            Sfx.Play(SfxId.UiBack);
            Flow.Show(MenuScreen.CatSelect);
            return;
        }

        _list.Step(input.HorizontalStep != 0 ? input.HorizontalStep : -input.VerticalStep);
        if (input.ConfirmPressed) _list.Confirm();
    }
}
