using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;
using System.Collections;

// Shows the Game Over panel and handles Retry / Main Menu.
// FIXES:
//  - Retry used the scene's build index. If the scene was not in Build Settings the index
//    is -1 and Retry crashed. It now falls back to reloading by name.
//  - Main Menu crashed if no "MainMenu" scene was in Build Settings. It now warns and
//    reloads the current level instead of freezing on the Game Over screen.
//  - Game audio is paused on Game Over and resumed on Retry / Main Menu.
//  - NEW: the dream restarts automatically a few seconds after Game Over (or press Retry
//    straight away). The message explains why (the Keeper caught you / fear swallowed you).
public class GameOverManager : MonoBehaviour
{
    public GameObject gameOverPanel;
    public string mainMenuSceneName = "MainMenu";
    public TextMeshProUGUI deathMessageText;     // found automatically (DeathMessage)
    public string defaultMessage = "THE KEEPER HAS CLAIMED YOU...\nTHE DREAM RESTARTS";
    public float autoRestartDelay = 4f;          // 0 = wait for the player to press Retry

    private bool gameIsOver = false;
    public bool IsGameOver { get { return gameIsOver; } }

    void Start()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;

        if (gameOverPanel != null)
            gameOverPanel.SetActive(false);
    }

    public void ShowGameOver()
    {
        ShowGameOver(null);
    }

    public void ShowGameOver(string message)
    {
        if (gameIsOver) return;
        gameIsOver = true;

        if (deathMessageText == null && gameOverPanel != null)
        {
            foreach (TextMeshProUGUI t in gameOverPanel.GetComponentsInChildren<TextMeshProUGUI>(true))
                if (t.gameObject.name == "DeathMessage") deathMessageText = t;
        }
        if (deathMessageText != null)
            deathMessageText.text = string.IsNullOrEmpty(message) ? defaultMessage : message;

        if (gameOverPanel != null)
            gameOverPanel.SetActive(true);
        else
            Debug.LogWarning("GameOverManager: Game Over Panel is not assigned.");

        Time.timeScale = 0f;
        AudioListener.pause = true;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (autoRestartDelay > 0f)
            StartCoroutine(AutoRestart());
    }

    IEnumerator AutoRestart()
    {
        yield return new WaitForSecondsRealtime(autoRestartDelay);
        Retry();
    }

    public void Retry()
    {
        ResumeTime();
        Scene current = SceneManager.GetActiveScene();

        if (current.buildIndex >= 0)
            SceneManager.LoadScene(current.buildIndex);
        else
            SceneManager.LoadScene(current.name);
    }

    public void GoToMainMenu()
    {
        ResumeTime();

        if (!string.IsNullOrWhiteSpace(mainMenuSceneName) &&
            Application.CanStreamedLevelBeLoaded(SceneNames.Resolve(mainMenuSceneName)))
        {
            SceneManager.LoadScene(SceneNames.Resolve(mainMenuSceneName));
        }
        else
        {
            Debug.LogWarning("Scene '" + mainMenuSceneName + "' is not in Build Settings. Reloading current level.");
            Retry();
        }
    }

    private void ResumeTime()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
    }
}
