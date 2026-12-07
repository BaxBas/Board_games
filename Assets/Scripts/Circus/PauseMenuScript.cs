using UnityEngine;

public class PauseMenuScript : MonoBehaviour
{
    [Tooltip("The pause panel. Must NOT be the object this script is on.")]
    [SerializeField] private GameObject pausePanel;
    [Tooltip("Pressing Escape also opens and closes the pause menu.")]
    [SerializeField] private bool escapeTogglesPause = true;

    private DiceRollScript dice;

    public bool IsPaused { get; private set; } = false;

    void Awake()
    {
        dice = FindFirstObjectByType<DiceRollScript>();

        // Always start unpaused (for example after coming back from a paused game)
        Time.timeScale = 1f;
        if (pausePanel != null)
            pausePanel.SetActive(false);
    }

    void Update()
    {
        if (escapeTogglesPause && Input.GetKeyDown(KeyCode.Escape))
        {
            if (IsPaused) ContinueGame();
            else PauseGame();
        }
    }

    // Hook to the pause button
    public void PauseGame()
    {
        if (IsPaused) return;

        IsPaused = true;
        Time.timeScale = 0f;                    // freezes movement, physics, timers
        if (dice != null) dice.isPaused = true; // dice ignores clicks
        if (pausePanel != null) pausePanel.SetActive(true);
    }

    // Hook to the Continue button in the pause menu
    public void ContinueGame()
    {
        if (!IsPaused) return;

        IsPaused = false;
        Time.timeScale = 1f;
        if (dice != null) dice.isPaused = false;
        if (pausePanel != null) pausePanel.SetActive(false);
    }

    // Safety: never leave the game frozen if this object is destroyed (scene change)
    void OnDestroy()
    {
        Time.timeScale = 1f;
    }
}