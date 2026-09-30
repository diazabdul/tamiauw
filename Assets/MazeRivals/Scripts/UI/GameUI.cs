using UnityEngine;
using UnityEngine.UI;

public class GameUI : MonoBehaviour
{
    [SerializeField] Text roundText;
    [SerializeField] Text timerText;
    [SerializeField] Text scoreText;
    [SerializeField] Text livesText;
    [SerializeField] GameObject playerAPanel;
    [SerializeField] Text playerAText;
    [SerializeField] GameObject playerBPanel;
    [SerializeField] Text playerBText;
    [SerializeField] GameObject swapPanel;
    [SerializeField] Text swapText;
    [SerializeField] GameObject matchEndPanel;
    [SerializeField] Text matchEndText;
    [SerializeField] Text trapCooldownText;
    [SerializeField] Text boostCooldownText;

    public void UpdateRound(int current, int total)
    {
        roundText.text = "Ronde " + current + "/" + total;
    }

    public void UpdateTimer(float seconds)
    {
        int s = Mathf.CeilToInt(seconds);
        timerText.text = s.ToString();
        timerText.color = s <= 10 ? Color.red : Color.white;
    }

    public void UpdateScore(int scoreA, int scoreB)
    {
        scoreText.text = "Pemain A: " + scoreA + "  |  Pemain B: " + scoreB;
    }

    public void UpdateLives(int remaining)
    {
        livesText.text = "Nyawa Miauw: " + remaining;
        livesText.color = remaining <= 1 ? Color.red : Color.white;
    }

    public void UpdatePlayerPanels(bool playerAIsTable)
    {
        string aRole = playerAIsTable ? "Tamy (MEJA)" : "Miauw (BOLA)";
        string bRole = playerAIsTable ? "Miauw (BOLA)" : "Tamy (MEJA)";

        playerAText.text = "PEMAIN A\n" + aRole + "\nWASD + Q";
        playerBText.text = "PEMAIN B\n" + bRole + "\nPanah + RShift";
    }

    public void UpdateTrapCooldown(float remaining)
    {
        if (remaining <= 0f)
        {
            trapCooldownText.text = "TRAP: Siap";
            trapCooldownText.color = Color.green;
        }
        else
        {
            trapCooldownText.text = "TRAP: " + remaining.ToString("F1") + "s";
            trapCooldownText.color = Color.yellow;
        }
    }

    public void UpdateBoostCooldown(float remaining)
    {
        if (remaining <= 0f)
        {
            boostCooldownText.text = "BOOST: Siap";
            boostCooldownText.color = Color.green;
        }
        else
        {
            boostCooldownText.text = "BOOST: " + remaining.ToString("F1") + "s";
            boostCooldownText.color = Color.yellow;
        }
    }

    public void ShowSwapScreen(string message)
    {
        swapPanel.SetActive(true);
        swapText.text = message + "\n\nTekan SPACE untuk lanjut";
        matchEndPanel.SetActive(false);
    }

    public void ShowMatchEnd(string result)
    {
        matchEndPanel.SetActive(true);
        matchEndText.text = result + "\n\nTekan R untuk main lagi";
    }

    public void HideAll()
    {
        swapPanel.SetActive(false);
        matchEndPanel.SetActive(false);
    }
}
