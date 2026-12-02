using System.Collections.Generic;
using UnityEngine;

// Dua pemain memilih kucing masing-masing; kucing yang sudah dikunci tidak bisa dipilih pemain lain.
public class CatSelectUI : MenuScreenBase
{
    [SerializeField] Transform cardContainer;
    [Tooltip("Kartu contoh (nonaktif) yang digandakan untuk tiap kucing di roster.")]
    [SerializeField] CatCardUI cardTemplate;
    [SerializeField] Color player1Color = new Color32(0xFF, 0x8A, 0x1F, 0xFF);
    [SerializeField] Color player2Color = new Color32(0xFF, 0x5A, 0x8A, 0xFF);
    [Tooltip("Jeda setelah kedua pemain siap sebelum pindah ke pemilihan level (detik).")]
    [SerializeField] float proceedDelay = 0.6f;

    readonly List<CatCardUI> _cards = new List<CatCardUI>();
    readonly int[] _cursor = new int[2];
    readonly bool[] _locked = new bool[2];
    float _proceedTimer = -1f;

    CatRoster Roster => Loader != null ? Loader.Cats : null;
    MatchSetup Match => Loader != null ? Loader.Match : null;

    protected override void OnEnter()
    {
        BuildCards();

        // Kursor mulai di kucing pilihan sebelumnya (main lagi), lalu pilihan dibuka ulang.
        int fallbackB = Mathf.Min(1, Mathf.Max(0, _cards.Count - 1));
        _cursor[0] = IndexOf(Match != null ? Match.A.cat : null, 0);
        _cursor[1] = IndexOf(Match != null ? Match.B.cat : null, fallbackB);
        _locked[0] = _locked[1] = false;
        if (Match != null) Match.ClearCats();
        _proceedTimer = -1f;
        Refresh();
    }

    void BuildCards()
    {
        if (cardContainer == null || cardTemplate == null || Roster == null) return;

        foreach (var card in _cards)
            if (card != null) Destroy(card.gameObject);
        _cards.Clear();

        cardTemplate.gameObject.SetActive(false);
        for (int i = 0; i < Roster.Count; i++)
        {
            CatDefinition cat = Roster.Get(i);
            if (cat == null) continue;
            CatCardUI card = Instantiate(cardTemplate, cardContainer);
            card.name = "Card_" + cat.displayName;
            card.gameObject.SetActive(true);
            card.Setup(cat);
            _cards.Add(card);
        }
    }

    int IndexOf(CatDefinition cat, int fallback)
    {
        for (int i = 0; i < _cards.Count; i++)
            if (_cards[i].Cat == cat) return i;
        return fallback;
    }

    void Update()
    {
        if (Inputs == null || _cards.Count < 2) return;

        if (_proceedTimer >= 0f)
        {
            _proceedTimer -= Time.unscaledDeltaTime;
            if (_proceedTimer < 0f) Flow.Show(MenuScreen.LevelSelect);
            return;
        }

        if (Inputs.MenuShared.BackPressed)
        {
            Sfx.Play(SfxId.UiBack);
            Flow.Show(MenuScreen.Home);
            return;
        }

        // Tombol kembali controller pemain yang belum mengunci kucing: kembali ke Home (seperti Esc).
        if ((!_locked[0] && Inputs.MenuA.BackPressed) || (!_locked[1] && Inputs.MenuB.BackPressed))
        {
            Sfx.Play(SfxId.UiBack);
            Flow.Show(MenuScreen.Home);
            return;
        }

        bool changed = HandlePlayer(0, Inputs.MenuA) | HandlePlayer(1, Inputs.MenuB);
        if (changed) Refresh();

        if (_locked[0] && _locked[1])
            _proceedTimer = proceedDelay;
    }

    bool HandlePlayer(int p, IMenuInput input)
    {
        int other = 1 - p;

        if (_locked[p])
        {
            // Konfirmasi lagi atau tombol kembali pribadi membatalkan pilihan.
            if (input.ConfirmPressed || input.BackPressed)
            {
                Sfx.Play(SfxId.UiBack);
                _locked[p] = false;
                SetMatchCat(p, null);
                return true;
            }
            return false;
        }

        int step = input.HorizontalStep;
        if (step != 0)
        {
            _cursor[p] = (_cursor[p] + step + _cards.Count) % _cards.Count;
            Sfx.Play(SfxId.UiMove);
            return true;
        }

        if (input.ConfirmPressed)
        {
            bool takenByOther = _locked[other] && _cursor[other] == _cursor[p];
            if (takenByOther)
            {
                Sfx.Play(SfxId.UiDenied);
                return false;
            }

            _locked[p] = true;
            CatDefinition picked = _cards[_cursor[p]].Cat;
            SetMatchCat(p, picked);
            Sfx.Play(SfxId.CatLockin);
            if (picked != null) Sfx.PlayVoice(picked.voiceHappy);
            return true;
        }
        return false;
    }

    void SetMatchCat(int p, CatDefinition cat)
    {
        if (Match == null) return;
        if (p == 0) Match.A.cat = cat;
        else Match.B.cat = cat;
    }

    void Refresh()
    {
        for (int i = 0; i < _cards.Count; i++)
        {
            int lockedBy = _locked[0] && _cursor[0] == i ? 1 : (_locked[1] && _cursor[1] == i ? 2 : 0);
            _cards[i].SetState(_cursor[0] == i, _cursor[1] == i, lockedBy, player1Color, player2Color);
        }
    }
}
