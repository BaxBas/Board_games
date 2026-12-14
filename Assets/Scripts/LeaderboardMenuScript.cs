using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class LeaderboardMenuScript : MonoBehaviour
{
    [Tooltip("The leaderboard window. Must NOT be the object this script is on.")]
    [SerializeField] private GameObject leaderboardPanel;
    [Tooltip("Optional: the main menu buttons panel, hidden while the leaderboard is open.")]
    [SerializeField] private GameObject mainMenuPanel;

    [Header("Scroll view")]
    [SerializeField] private ScrollRect scrollRect;
    [Tooltip("The Content object inside the Scroll View (Scroll View > Viewport > Content).")]
    [SerializeField] private Transform contentParent;
    [Tooltip("One row. Its TMP texts are filled in hierarchy order: rank, name, points, time, bad tiles, date.")]
    [SerializeField] private GameObject rowPrefab;
    [Tooltip("Optional text shown when there are no scores yet.")]
    [SerializeField] private GameObject emptyMessage;

    [SerializeField] private int maxEntries = 100;

    [Header("Game mode switch")]
    [Tooltip("The leaderboard title text. It changes with the game mode.")]
    [SerializeField] private TMP_Text titleText;
    [Tooltip("Mode names, in the order the arrows go through them. Must match the name used when saving.")]
    [SerializeField] private string[] gameModeNames = { "Circus", "Monopoly" };
    [Tooltip("Title shown for each mode, same order as the names. Leave empty to use '<name> Leaderboard'.")]
    [SerializeField] private string[] gameModeTitles = { "Circus Leaderboard", "Monopoly Leaderboard" };

    [Header("Delete scores")]
    [Tooltip("Optional 'are you sure?' panel. If empty, the scores are deleted right away. Keep it inactive in the scene.")]
    [SerializeField] private GameObject confirmPanel;
    [Tooltip("Optional text in the confirm panel.")]
    [SerializeField] private TMP_Text confirmText;

    private int modeIndex = 0;

    void Awake()
    {
        if (leaderboardPanel != null)
            leaderboardPanel.SetActive(false);
        if (confirmPanel != null)
            confirmPanel.SetActive(false);
    }

    // Hook to the delete button. Asks first if there is a confirm panel.
    public void RequestClear()
    {
        if (confirmPanel == null)
        {
            ConfirmClear();
            return;
        }

        if (confirmText != null)
            confirmText.text = "Delete all " + CurrentMode() + " scores?\nThis can't be undone.";

        confirmPanel.SetActive(true);
    }

    // Hook to the "Yes" button in the confirm panel
    public void ConfirmClear()
    {
        if (confirmPanel != null) confirmPanel.SetActive(false);

        LeaderboardStorage.ClearMode(CurrentMode());
        Refresh();
    }

    // Hook to the "No" button in the confirm panel
    public void CancelClear()
    {
        if (confirmPanel != null) confirmPanel.SetActive(false);
    }

    // Hook to the right arrow
    public void NextMode()
    {
        modeIndex = (modeIndex + 1) % gameModeNames.Length;
        Refresh();
    }

    // Hook to the left arrow
    public void PreviousMode()
    {
        modeIndex = (modeIndex - 1 + gameModeNames.Length) % gameModeNames.Length;
        Refresh();
    }

    // Hook to the Leaderboard button
    public void Open()
    {
        if (mainMenuPanel != null) mainMenuPanel.SetActive(false);
        if (leaderboardPanel != null) leaderboardPanel.SetActive(true);

        Refresh();
    }

    // Hook to the leaderboard's Back/Close button
    public void Close()
    {
        if (confirmPanel != null) confirmPanel.SetActive(false);
        if (leaderboardPanel != null) leaderboardPanel.SetActive(false);
        if (mainMenuPanel != null) mainMenuPanel.SetActive(true);
    }

    private void Refresh()
    {
        // Remove the old rows
        foreach (Transform child in contentParent)
            Destroy(child.gameObject);

        UpdateTitle();

        List<LeaderboardStorage.Entry> scores = LeaderboardStorage.LoadSorted(CurrentMode());

        if (emptyMessage != null)
            emptyMessage.SetActive(scores.Count == 0);

        int count = Mathf.Min(scores.Count, maxEntries);
        for (int i = 0; i < count; i++)
        {
            GameObject row = Instantiate(rowPrefab, contentParent);
            FillRow(row, i + 1, scores[i]);
        }

        // Start at the top of the list
        if (scrollRect != null)
        {
            Canvas.ForceUpdateCanvases();
            scrollRect.verticalNormalizedPosition = 1f;
        }
    }

    private string CurrentMode()
    {
        return gameModeNames[modeIndex];
    }

    private void UpdateTitle()
    {
        if (titleText == null) return;

        bool hasCustomTitle = gameModeTitles != null &&
                              modeIndex < gameModeTitles.Length &&
                              !string.IsNullOrEmpty(gameModeTitles[modeIndex]);

        titleText.text = hasCustomTitle
            ? gameModeTitles[modeIndex]
            : CurrentMode() + " Leaderboard";
    }

    private void FillRow(GameObject row, int rank, LeaderboardStorage.Entry entry)
    {
        TMP_Text[] texts = row.GetComponentsInChildren<TMP_Text>(true);

        string[] values =
        {
            rank.ToString(),
            entry.playerName,
            entry.points.ToString(),
            FormatTime(entry.timeSeconds),
            entry.badTiles.ToString(),
            entry.date
        };

        for (int i = 0; i < texts.Length && i < values.Length; i++)
            texts[i].text = values[i];
    }

    private string FormatTime(float seconds)
    {
        int s = Mathf.FloorToInt(seconds);
        return (s / 60).ToString("00") + ":" + (s % 60).ToString("00");
    }
}