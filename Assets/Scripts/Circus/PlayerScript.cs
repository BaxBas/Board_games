using System.Collections.Generic;
using UnityEngine;

public class PlayerScript : MonoBehaviour
{
    public GameObject[] playerPrefabs;
    int characterIndex;
    public GameObject spawnPoint;
    [Tooltip("Parent object holding the 16 tiles. Child order = walking order.")]
    public Transform tilesParent;
    public TurnManagerScript turnManager;

    int[] otherPlayers;
    int otherPlayersIndex;
    private const string playerNameTxt = "playerNames";

    void Start()
    {
        // Collect tiles in hierarchy order
        Transform[] tiles = new Transform[tilesParent.childCount];
        for (int i = 0; i < tiles.Length; i++)
            tiles[i] = tilesParent.GetChild(i);

        List<PlayerMovementScript> spawned = new List<PlayerMovementScript>();

        characterIndex = PlayerPrefs.GetInt("SelectedCharacter", 0);
        GameObject mainCharacter = Instantiate(
            playerPrefabs[characterIndex], spawnPoint.transform.position,
            Quaternion.identity);

        mainCharacter.GetComponent<NameScript>().SetPlayerName(
            PlayerPrefs.GetString("PlayerName", "PlayerName"));
        spawned.Add(SetupMovement(mainCharacter, tiles));

        otherPlayers = new int[PlayerPrefs.GetInt("PlayerCount")];
        string[] nameArray = ReadLinesFromFile(playerNameTxt);

        for (int i = 0; i < otherPlayers.Length - 1; i++)
        {
            spawnPoint.transform.position += new Vector3(0.2f, 0, 0.08f);
            otherPlayersIndex = Random.Range(0, playerPrefabs.Length);
            GameObject character = Instantiate(
                playerPrefabs[otherPlayersIndex],
                spawnPoint.transform.position,
                Quaternion.identity);

            character.GetComponent<NameScript>().SetPlayerName(
                nameArray[Random.Range(0, nameArray.Length)]);
            spawned.Add(SetupMovement(character, tiles));
        }

        turnManager.StartGame(spawned);
    }

    // Adds the movement script and remembers each player's offset on tile 0,
    // so players stay side by side as they walk.
    PlayerMovementScript SetupMovement(GameObject character, Transform[] tiles)
    {
        PlayerMovementScript movement = character.GetComponent<PlayerMovementScript>();
        if (movement == null)
            movement = character.AddComponent<PlayerMovementScript>();

        Vector3 offset = character.transform.position - tiles[0].position;
        movement.Setup(tiles, offset);
        return movement;
    }

    string[] ReadLinesFromFile(string playerNameTxt)
    {
        TextAsset textAsset = Resources.Load<TextAsset>(playerNameTxt);

        if (textAsset != null)
        {
            return textAsset.text.Split(new[] { '\r', '\n' },
                System.StringSplitOptions.RemoveEmptyEntries);
        }
        else
        {
            Debug.LogError("Failed to load player names from " + playerNameTxt);
            return new string[0];
        }
    }
}