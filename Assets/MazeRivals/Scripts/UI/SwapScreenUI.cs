using TMPro;
using UnityEngine;

// Layar "Swap Roles!" sebelum tiap ronde: dua kartu peran, nomor ronde, dan ajakan lanjut.
public class SwapScreenUI : MonoBehaviour
{
    [SerializeField] TMP_Text title;
    [SerializeField] TMP_Text roundText;
    [SerializeField] RoleCardUI cardA;
    [SerializeField] RoleCardUI cardB;
    [Tooltip("Ikon panah tukar di tengah. Disembunyikan pada ronde pertama (belum ada yang ditukar).")]
    [SerializeField] GameObject swapIcon;

    public void Show(bool firstRound, int round, int totalRounds, bool playerAIsTable, PlayerSlot playerA, PlayerSlot playerB)
    {
        gameObject.SetActive(true);

        if (title != null) title.text = firstRound ? "Get Ready!" : "Swap Roles!";
        if (roundText != null) roundText.text = "ROUND " + round + " OF " + totalRounds;
        if (swapIcon != null) swapIcon.SetActive(!firstRound);

        if (cardA != null) cardA.Apply(playerA, playerAIsTable, true);
        if (cardB != null) cardB.Apply(playerB, !playerAIsTable, false);
    }

    public void Hide() => gameObject.SetActive(false);
}
