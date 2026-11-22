using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Layar pilihan tutorial (dibuka dari tombol Tutorial di Home): Basic Move atau Obstacle.
// Kartunya dibuat di prefab menu, bukan dari kode. Kiri/kanan pilih, Confirm menonton, Back kembali ke Home.
public class TutorialSelectUI : MenuScreenBase
{
    [SerializeField] TutorialCardUI[] cards;

    readonly MenuButtonList _list = new MenuButtonList();

    void Awake()
    {
        foreach (var card in cards)
        {
            if (card == null || card.Button == null) continue;
            int part = card.Part;
            card.Button.onClick.AddListener(() => Play(part));
        }
    }

    protected override void OnEnter()
    {
        var buttons = new List<Button>();
        foreach (var card in cards) if (card != null && card.Button != null) buttons.Add(card.Button);
        _list.Set(buttons);
        RefreshCards();
    }

    void RefreshCards()
    {
        for (int i = 0; i < cards.Length; i++)
            if (cards[i] != null) cards[i].Refresh(i == _list.Index);
    }

    void Play(int part)
    {
        LevelData tutorial = Loader != null && Loader.Registry != null ? Loader.Registry.Tutorial : null;
        if (tutorial == null || Loader.IsLoading) return;
        GameSceneLoader.AfterTutorial = null;
        GameSceneLoader.TutorialPart = part;
        GameSceneLoader.TutorialReturnScreen = MenuScreen.TutorialSelect;
        Loader.LoadLevel(tutorial);
    }

    void Update()
    {
        if (Inputs == null) return;
        IMenuInput input = Inputs.MenuAny;

        if (input.BackPressed)
        {
            Sfx.Play(SfxId.UiBack);
            Flow.Show(MenuScreen.Home);
            return;
        }

        _list.Step(input.HorizontalStep != 0 ? input.HorizontalStep : -input.VerticalStep);
        RefreshCards();
        if (input.ConfirmPressed) _list.Confirm();
    }
}
