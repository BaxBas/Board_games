using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

// Everything that is saved to disk:
//  1. The menu's player data (characters, names, player count)  -> playerData.json
//  2. The leaderboard scores of every game mode                 -> leaderboard.json
public class SaveLoadScript : MonoBehaviour
{
    // =====================================================================
    //  1. Player data from the menu
    // =====================================================================

    public string saveFileName = "playerData.json";

    [Serializable]
    public class GameData
    {
        public int[] characterIndices;
        public string[] characterNames;
        public int playerCount;
    }

    private GameData gameData = new GameData();

    public void SavePlayerData(int[] characterIndices,
        string[] characterNames, int playerCount)
    {
        gameData.characterIndices = characterIndices;
        gameData.characterNames = characterNames;
        gameData.playerCount = playerCount;
        string json = JsonUtility.ToJson(gameData);
        File.WriteAllText(Application.persistentDataPath + "/" + saveFileName, json);
        Debug.Log("Player data saved to " +
            Application.persistentDataPath + "/" + saveFileName);
    }

    public void LoadPlayerData()
    {
        string filePath = Application.persistentDataPath + "/" + saveFileName;

        if (File.Exists(filePath))
        {
            string json = File.ReadAllText(filePath);
            gameData = JsonUtility.FromJson<GameData>(json);
            Debug.Log("Player data loaded from " + filePath + " (" +
                gameData.playerCount + " players)");
        }
        else
        {
            Debug.LogWarning("Save file not found at " + filePath);
        }
    }

    // =====================================================================
    //  2. Leaderboard scores (static: call SaveLoadScript.AddScores(...) etc., no scene object needed)
    // =====================================================================

    private const string ScoreFileName = "leaderboard.json";

    // Scores saved before game modes existed have no mode, and they came from the circus game
    private const string LegacyMode = "Circus";

    [Serializable]
    public class ScoreEntry
    {
        public string gameMode;
        public string playerName;
        public int points;
        public int badTiles;
        public float timeSeconds;
        public string date;
    }

    [Serializable]
    private class ScoreData
    {
        public List<ScoreEntry> entries = new List<ScoreEntry>();
    }

    private static string ScoreFilePath => Path.Combine(Application.persistentDataPath, ScoreFileName);

    // Adds this game's results to the file (keeps everything from earlier games).
    public static void AddScores(List<ScoreEntry> newEntries, string gameMode)
    {
        try
        {
            ScoreData data = LoadScoreData();
            string now = DateTime.Now.ToString("yyyy-MM-dd HH:mm");

            foreach (ScoreEntry e in newEntries)
            {
                e.gameMode = gameMode;
                e.date = now;
                data.entries.Add(e);
            }

            File.WriteAllText(ScoreFilePath, JsonUtility.ToJson(data, true));
            Debug.Log("Scores saved to " + ScoreFilePath);
        }
        catch (Exception ex)
        {
            Debug.LogError("Could not save scores: " + ex.Message);
        }
    }

    // Scores of one game mode, highest points first (ties: faster time first).
    // Pass null to get every mode together.
    public static List<ScoreEntry> LoadScores(string gameMode = null)
    {
        IEnumerable<ScoreEntry> entries = LoadScoreData().entries;

        if (gameMode != null)
            entries = entries.Where(e => ModeOf(e) == gameMode);

        return entries
            .OrderByDescending(e => e.points)
            .ThenBy(e => e.timeSeconds)
            .ToList();
    }

    // Deletes all saved scores of one game mode. Other modes are left untouched.
    public static void ClearScores(string gameMode)
    {
        try
        {
            ScoreData data = LoadScoreData();
            int removed = data.entries.RemoveAll(e => ModeOf(e) == gameMode);

            File.WriteAllText(ScoreFilePath, JsonUtility.ToJson(data, true));
            Debug.Log("Scores: deleted " + removed + " " + gameMode + " scores.");
        }
        catch (Exception ex)
        {
            Debug.LogError("Could not clear scores: " + ex.Message);
        }
    }

    private static string ModeOf(ScoreEntry e)
    {
        return string.IsNullOrEmpty(e.gameMode) ? LegacyMode : e.gameMode;
    }

    private static ScoreData LoadScoreData()
    {
        try
        {
            if (File.Exists(ScoreFilePath))
            {
                ScoreData data = JsonUtility.FromJson<ScoreData>(File.ReadAllText(ScoreFilePath));
                if (data != null && data.entries != null)
                    return data;
            }
        }
        catch (Exception ex)
        {
            Debug.LogError("Could not read scores: " + ex.Message);
        }

        return new ScoreData();
    }
}