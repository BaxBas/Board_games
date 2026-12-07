using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

// Saves and loads finished-game scores. Nothing to attach to an object:
// call LeaderboardStorage.AddResults(...) to save and LeaderboardStorage.LoadSorted() to read.
public static class LeaderboardStorage
{
    private const string FileName = "leaderboard.json";

    [Serializable]
    public class Entry
    {
        public string playerName;
        public int points;
        public int badTiles;
        public float timeSeconds;
        public string date;     // e.g. 2026-12-07 18:42
    }

    [Serializable]
    private class LeaderboardData
    {
        public List<Entry> entries = new List<Entry>();
    }

    private static string FilePath => Path.Combine(Application.persistentDataPath, FileName);

    // Adds this game's results to the file (keeps everything from earlier games).
    public static void AddResults(List<Entry> newEntries)
    {
        try
        {
            LeaderboardData data = LoadData();
            string now = DateTime.Now.ToString("yyyy-MM-dd HH:mm");

            foreach (Entry e in newEntries)
            {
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

    // All saved scores, highest points first (ties: faster time first).
    public static List<Entry> LoadSorted()
    {
        return LoadData().entries
            .OrderByDescending(e => e.points)
            .ThenBy(e => e.timeSeconds)
            .ToList();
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