using System.Collections.Generic;
using UnityEngine;

public class PlayerScript : MonoBehaviour
{
    public GameObject[] playerPrefabs;
    public GameObject spawnPoint;
    [Tooltip("Parent object holding the 16 tiles. Child order = walking order.")]
    public Transform tilesParent;
    public TurnManagerScript turnManager;
    [Tooltip("Spacing between players on the starting tile.")]
    public Vector3 spawnSpacing = new Vector3(0.2f, 0f, 0.08f);

    void Start()
    {
        // Collect tiles in hierarchy order
        Transform[] tiles = new Transform[tilesParent.childCount];
        for (int i = 0; i < tiles.Length; i++)
            tiles[i] = tilesParent.GetChild(i);

        int playerCount = PlayerPrefs.GetInt("PlayerCount", 2);
        List<PlayerMovementScript> spawned = new List<PlayerMovementScript>();

        for (int i = 0; i < playerCount; i++)
        {
            int characterIndex = PlayerPrefs.GetInt("Player" + i + "_Character", 0);
            string playerName = PlayerPrefs.GetString("Player" + i + "_Name", "Player " + (i + 1));

            Vector3 position = spawnPoint.transform.position + spawnSpacing * i;
            GameObject character = Instantiate(
                playerPrefabs[characterIndex], position, Quaternion.identity);

            character.GetComponent<NameScript>().SetPlayerName(playerName);
            spawned.Add(SetupMovement(character, tiles));
        }

        // Players take turns in the order they were entered in the menu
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
}