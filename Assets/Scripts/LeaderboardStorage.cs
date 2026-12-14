using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

// Saves and loads finished-game scores for all game modes in one file.
// Save:  LeaderboardStorage.AddResults(entries, "Circus");
// Load:  LeaderboardStorage.LoadSorted("Circus");
public static class LeaderboardStorage
{
    private const string FileName = "leaderboard.json";

    // Entries saved before game modes existed have no mode, and they came from the circus game
    private const string LegacyMode = "Circus";

    [Serializable]
    public class Entry
    {
        public string gameMode;
        public string playerName;
        public int points;
        public int badTiles;
        public float timeSeconds;
        public string date;     // e.g. 2026-12-10 18:42
    }

    [Serializable]
    private class LeaderboardData
    {
        public List<Entry> entries = new List<Entry>();
    }

    private static string FilePath => Path.Combine(Application.persistentDataPath, FileName);

    // Adds this game's results to the file (keeps everything from earlier games).
    public static void AddResults(List<Entry> newEntries, string gameMode)
    {
        try
        {
            LeaderboardData data = LoadData();
            string now = DateTime.Now.ToString("yyyy-MM-dd HH:mm");

            foreach (Entry e in newEntries)
            {
                e.gameMode = gameMode;
                e.date = now;
                data.entries.Add(e);
            }

            File.WriteAllText(FilePath, JsonUtility.ToJson(data, true));
            Debug.Log("Leaderboard saved to " + FilePath);
        }
        catch (Exception ex)
        {
            Debug.LogError("Could not save leaderboard: " + ex.Message);
        }
    }

    // Deletes all saved scores of one game mode. Other modes are left untouched.
    public static void ClearMode(string gameMode)
    {
        try
        {
            LeaderboardData data = LoadData();
            int removed = data.entries.RemoveAll(e => ModeOf(e) == gameMode);

            File.WriteAllText(FilePath, JsonUtility.ToJson(data, true));
            Debug.Log("Leaderboard: deleted " + removed + " " + gameMode + " scores.");
        }
        catch (Exception ex)
        {
            Debug.LogError("Could not clear leaderboard: " + ex.Message);
        }
    }

    // Scores of one game mode, highest points first (ties: faster time first).
    // Pass null to get every mode together.
    public static List<Entry> LoadSorted(string gameMode = null)
    {
        IEnumerable<Entry> entries = LoadData().entries;

        if (gameMode != null)
            entries = entries.Where(e => ModeOf(e) == gameMode);

        return entries
            .OrderByDescending(e => e.points)
            .ThenBy(e => e.timeSeconds)
            .ToList();
    }

    private static string ModeOf(Entry e)
    {
        return string.IsNullOrEmpty(e.gameMode) ? LegacyMode : e.gameMode;
    }

    private static LeaderboardData LoadData()
    {
        try
        {
            if (File.Exists(FilePath))
            {
                LeaderboardData data = JsonUtility.FromJson<LeaderboardData>(File.ReadAllText(FilePath));
                if (data != null && data.entries != null)
                    return data;
            }
        }
        catch (Exception ex)
        {
            Debug.LogError("Could not read leaderboard: " + ex.Message);
        }

        return new LeaderboardData();
    }
}