using UnityEngine;
using System.IO;

public class SaveLoadScript : MonoBehaviour
{
    public string saveFileName = "playerData.json";

    [System.Serializable]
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
}