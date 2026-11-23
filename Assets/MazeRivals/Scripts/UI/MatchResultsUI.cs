using TMPro;
using UnityEngine;

// Layar "Match Over": pemenang di kiri (besar, senang), lawan di kanan (kecil, panik). Seri: keduanya normal tanpa trofi.
public class MatchResultsUI : MonoBehaviour
{
    [SerializeField] TMP_Text headline;
    [SerializeField] GameObject trophyLeft;
    [SerializeField] GameObject trophyRight;
    [SerializeField] ResultColumnUI leftColumn;
    [SerializeField] ResultColumnUI rightColumn;

    // playerAWon: true = A menang, false = B menang, null = seri.
    public void Show(PlayerSlot playerA, PlayerSlot playerB, int scoreA, int scoreB,
        float bestFinishA, float bestFinishB, bool? playerAWon, MatchReason reason = MatchReason.None)
    {
        gameObject.SetActive(true);

        if (playerAWon == null)
        {
            SetHeadline("It's a Draw!", Color.white, false);
            if (leftColumn != null) leftColumn.Apply(playerA, CatExpression.Normal, scoreA, bestFinishA, false, 1f);
            if (rightColumn != null) rightColumn.Apply(playerB, CatExpression.Normal, scoreB, bestFinishB, false, 1f);
            return;
        }

        bool aWon = playerAWon.Value;
        PlayerSlot winner = aWon ? playerA : playerB;
        PlayerSlot loser = aWon ? playerB : playerA;

        string name = winner != null && !string.IsNullOrWhiteSpace(winner.nickname)
            ? winner.nickname.Trim()
            : (aWon ? "Player A" : "Player B");
        Color accent = winner != null && winner.cat != null ? winner.cat.accentColor : Color.white;
        SetHeadline(name + " Wins!", accent, true);

        if (leftColumn != null)
            leftColumn.Apply(winner, CatExpression.Happy, aWon ? scoreA : scoreB, aWon ? bestFinishA : bestFinishB, true, 1f);
        if (rightColumn != null)
            rightColumn.Apply(loser, CatExpression.Panic, aWon ? scoreB : scoreA, aWon ? bestFinishB : bestFinishA, false, 0.85f);
    }

    void SetHeadline(string text, Color color, bool trophies)
    {
        if (headline != null)
        {
            headline.text = text;
            headline.color = color;
        }
        if (trophyLeft != null) trophyLeft.SetActive(trophies);
        if (trophyRight != null) trophyRight.SetActive(trophies);
    }

    public void Hide() => gameObject.SetActive(false);
}
