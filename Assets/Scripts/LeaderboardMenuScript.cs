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

    void Awake()
    {
        if (leaderboardPanel != null)
            leaderboardPanel.SetActive(false);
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
        if (leaderboardPanel != null) leaderboardPanel.SetActive(false);
        if (mainMenuPanel != null) mainMenuPanel.SetActive(true);
    }

    private void Refresh()
    {
        // Remove the old rows
        foreach (Transform child in contentParent)
            Destroy(child.gameObject);

        List<LeaderboardStorage.Entry> scores = LeaderboardStorage.LoadSorted();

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