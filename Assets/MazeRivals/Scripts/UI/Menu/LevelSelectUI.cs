using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Pemilihan level oleh pemain mana pun. Kembali ke Cat Select dengan tombol kembali.
public class LevelSelectUI : MenuScreenBase
{
    [SerializeField] Transform cardContainer;
    [Tooltip("Kartu contoh (nonaktif) yang digandakan untuk tiap level di LevelRegistry.")]
    [SerializeField] LevelCardUI cardTemplate;

    [Header("Panel info (level terpilih)")]
    [SerializeField] LevelPreviewPlayer preview;
    [SerializeField] TMP_Text detailName;
    [SerializeField] TMP_Text detailDescription;
    [SerializeField] TMP_Text detailStats;

    readonly List<LevelCardUI> _cards = new List<LevelCardUI>();
    readonly MenuButtonList _list = new MenuButtonList();
    bool _built;

    protected override void OnEnter()
    {
        if (!_built) BuildCards();
        var buttons = new List<Button>();
        foreach (var card in _cards) buttons.Add(card.Button);
        _list.Set(buttons);
        RefreshSelection();
    }

    // Dipanggil saat layar dibuka dan tiap pilihan berpindah (bukan tiap frame).
    void RefreshSelection()
    {
        for (int i = 0; i < _cards.Count; i++) _cards[i].Refresh(i == _list.Index);
        if (_list.Index < 0 || _list.Index >= _cards.Count) return;
        LevelData level = _cards[_list.Index].Level;
        if (level == null) return;
        if (preview != null) preview.Show(level);

        float duration = level.roundDuration > 0f ? level.roundDuration : (Loader != null ? Loader.Config.roundDuration : 60f);
        string best = LevelRecords.TryGet(level.levelName, out float t) ? LevelDisplay.FormatTime(t) : "--";
        if (detailName != null) detailName.text = level.levelName;
        if (detailDescription != null) detailDescription.text = Body(level.description);
        if (detailStats != null) detailStats.text = Mathf.RoundToInt(duration) + " SEC     BEST " + best;
    }

    // Kalimat pertama (Easy/Hard) sudah tampil sebagai chip, jadi dibuang dari deskripsi.
    static string Body(string description)
    {
        if (string.IsNullOrEmpty(description)) return "";
        int dot = description.IndexOf('.');
        string first = dot > 0 ? description.Substring(0, dot).Trim() : "";
        return first == "Easy" || first == "Hard" ? description.Substring(dot + 1).Trim() : description;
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

        int before = _list.Index;
        _list.Step(input.HorizontalStep != 0 ? input.HorizontalStep : -input.VerticalStep);
        if (_list.Index != before) RefreshSelection();
        if (input.ConfirmPressed) _list.Confirm();
    }
}
