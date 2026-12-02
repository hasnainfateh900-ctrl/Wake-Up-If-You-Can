using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;

// Esc pause menu.
// FIXES:
//  - PAUSE AFTER DEATH: pressing Esc on the Game Over screen opened the pause menu, and
//    "Resume" set time back to normal, so the dead player could keep playing. Pausing is
//    now blocked once the game is over.
//  - PAUSE DURING INTRO: Resume always re-enabled player movement, so pausing during the
//    opening monologue let the player walk around in the black screen. It now restores
//    movement only if it was on before pausing.
//  - Game audio (heartbeat, ambience) now pauses with the game.
//  - Main Menu no longer crashes if the scene is missing from Build Settings.
public class PauseMenu : MonoBehaviour
{
    [Header("References")]
    public GameObject pauseMenuPanel;
    public Behaviour playerMovement;
    public GameOverManager gameOverManager;   // found automatically if empty

    [Header("Main Menu")]
    public string mainMenuSceneName = "MainMenu";

    private bool isPaused = false;
    private bool movementWasEnabled = true;

    public bool IsPaused { get { return isPaused; } }

    void Start()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;

        if (pauseMenuPanel != null)
            pauseMenuPanel.SetActive(false);

        if (gameOverManager == null)
            gameOverManager = FindFirstObjectByType<GameOverManager>();
    }

    void Update()
    {
        if (Keyboard.current != null &&
            Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            if (isPaused)
                ResumeGame();
            else
                PauseGame();
        }
    }

    public void PauseGame()
    {
        if (isPaused) return;
        if (gameOverManager != null && gameOverManager.IsGameOver) return;

        isPaused = true;

        if (pauseMenuPanel != null)
            pauseMenuPanel.SetActive(true);

        if (playerMovement != null)
        {
            movementWasEnabled = playerMovement.enabled;
            playerMovement.enabled = false;
        }

        Time.timeScale = 0f;
        AudioListener.pause = true;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void ResumeGame()
    {
        if (!isPaused) return;
        isPaused = false;

        if (pauseMenuPanel != null)
            pauseMenuPanel.SetActive(false);

        Time.timeScale = 1f;
        AudioListener.pause = false;

        if (playerMovement != null)
            playerMovement.enabled = movementWasEnabled;

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    public void GoToMainMenu()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;

        if (Application.CanStreamedLevelBeLoaded(SceneNames.Resolve(mainMenuSceneName)))
            SceneManager.LoadScene(SceneNames.Resolve(mainMenuSceneName));
        else
            Debug.LogError("Scene '" + mainMenuSceneName + "' is not in File > Build Settings.");
    }

    public void QuitGame()
    {
        Time.timeScale = 1f;
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;   // Quit also works in the editor now
#else
        Application.Quit();
#endif
    }
}
