// Pilihan pemain untuk satu match: nickname dan kucing. Disimpan di GameSceneLoader (persisten).
public class PlayerSlot
{
    public string nickname;
    public CatDefinition cat;

    public PlayerSlot(string defaultNickname)
    {
        nickname = defaultNickname;
    }
}

public class MatchSetup
{
    public readonly PlayerSlot A = new PlayerSlot("Player A");
    public readonly PlayerSlot B = new PlayerSlot("Player B");

    public PlayerSlot Get(bool playerA) => playerA ? A : B;

    public bool IsComplete => A.cat != null && B.cat != null && A.cat != B.cat;

    public void ClearCats()
    {
        A.cat = null;
        B.cat = null;
    }

    // Dipakai saat level di-play langsung tanpa Cat Select: dua kucing pertama yang berbeda.
    public void EnsureDefaults(CatRoster roster)
    {
        if (IsComplete || roster == null || roster.Count < 2) return;
        if (A.cat == null) A.cat = roster.Get(0) != B.cat ? roster.Get(0) : roster.Get(1);
        if (B.cat == null || B.cat == A.cat)
        {
            for (int i = 0; i < roster.Count; i++)
            {
                if (roster.Get(i) != A.cat)
                {
                    B.cat = roster.Get(i);
                    break;
                }
            }
        }
    }
}
