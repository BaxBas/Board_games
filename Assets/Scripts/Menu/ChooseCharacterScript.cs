using TMPro;
using UnityEngine;

public class ChooseCharacterScript : MonoBehaviour
{
    public GameObject[] characters;
    public GameObject inputField;
    public SceneChangerScript sceneChangerScript;

    [Header("Player count step")]
    public int minPlayers = 2;
    public int maxPlayers = 7;
    public int playerCount = 2;
    public TMP_Text playerCountText;
    [Tooltip("Panel with the player count buttons. Must NOT be the object this script is on.")]
    public GameObject playerCountPanel;
    [Tooltip("Panel with the character picker and name field. Must NOT be the object this script is on.")]
    public GameObject characterPanel;

    [Header("Game mode")]
    [Tooltip("The dropdown in the player count panel.")]
    public TMP_Dropdown gameModeDropdown;
    [Tooltip("Scene names in the same order as the dropdown options. Every scene must be in Build Settings.")]
    public string[] gameSceneNames = { "Circus", "Monopoly" };

    [Header("Per-player step")]
    public TMP_Text playerTitleText;        // e.g. "Player 1 of 4"
    public TMP_Text confirmButtonText;      // shows "Next" or "Play"

    int characterIndex;
    int currentPlayer;
    int[] chosenCharacters;
    string[] chosenNames;
    TMP_InputField input;

    void Awake()
    {
        input = inputField.GetComponent<TMP_InputField>();
        playerCount = Mathf.Clamp(playerCount, minPlayers, maxPlayers);

        foreach (GameObject character in characters)
            character.SetActive(false);

        characterIndex = 0;
        characters[characterIndex].SetActive(true);

        UpdateCountText();

        // Both panels start hidden. The Start button opens the player count panel.
        if (playerCountPanel != null) playerCountPanel.SetActive(false);
        if (characterPanel != null) characterPanel.SetActive(false);
    }

    // Optional: hook the Start button to this if you don't use SetActiveScript for it.
    public void OpenPlayerCountStep()
    {
        ShowCountStep();
    }

    // ---------- Step 1: player count ----------

    public void IncreasePlayerCount()
    {
        playerCount = Mathf.Min(playerCount + 1, maxPlayers);
        UpdateCountText();
    }

    public void DecreasePlayerCount()
    {
        playerCount = Mathf.Max(playerCount - 1, minPlayers);
        UpdateCountText();
    }

    // Hook this to the "Continue" button on the player count panel
    public void ConfirmPlayerCount()
    {
        chosenCharacters = new int[playerCount];
        chosenNames = new string[playerCount];
        currentPlayer = 0;

        if (playerCountPanel != null) playerCountPanel.SetActive(false);
        if (characterPanel != null) characterPanel.SetActive(true);

        LoadPlayerSlot();
    }

    void ShowCountStep()
    {
        if (playerCountPanel != null) playerCountPanel.SetActive(true);
        if (characterPanel != null) characterPanel.SetActive(false);
    }

    void UpdateCountText()
    {
        if (playerCountText != null)
            playerCountText.text = playerCount.ToString();
    }

    // ---------- Step 2: each player picks a character and name ----------

    public void NextCharacter()
    {
        ShowCharacter((characterIndex + 1) % characters.Length);
    }

    public void PrevioustCharacter()
    {
        ShowCharacter((characterIndex - 1 + characters.Length) % characters.Length);
    }

    void ShowCharacter(int index)
    {
        characters[characterIndex].SetActive(false);
        characterIndex = index;
        characters[characterIndex].SetActive(true);
    }

    // Same method name as before, so the existing Play button keeps working.
    // It now acts as "Next" for every player except the last one.
    public void Play()
    {
        string playerName = input.text.Trim();

        if (playerName.Length <= 2)
        {
            input.Select();
            return;
        }

        chosenCharacters[currentPlayer] = characterIndex;
        chosenNames[currentPlayer] = playerName;

        if (currentPlayer < playerCount - 1)
        {
            currentPlayer++;
            LoadPlayerSlot();
        }
        else
        {
            StartGame();
        }
    }

    // Hook this to a "Back" button
    public void Back()
    {
        if (currentPlayer > 0)
        {
            currentPlayer--;
            LoadPlayerSlot();
        }
        else
        {
            ShowCountStep();
        }
    }

    // Shows the saved choice for this player, or a fresh slot
    void LoadPlayerSlot()
    {
        bool hasSaved = !string.IsNullOrEmpty(chosenNames[currentPlayer]);

        ShowCharacter(hasSaved ? chosenCharacters[currentPlayer] : 0);
        input.text = hasSaved ? chosenNames[currentPlayer] : "";

        if (playerTitleText != null)
            playerTitleText.text = "Player " + (currentPlayer + 1) + " of " + playerCount;

        if (confirmButtonText != null)
            confirmButtonText.text = currentPlayer == playerCount - 1 ? "Play" : "Next";
    }

    // ---------- Finish ----------

    void StartGame()
    {
        PlayerPrefs.SetInt("PlayerCount", playerCount);
        for (int i = 0; i < playerCount; i++)
        {
            PlayerPrefs.SetInt("Player" + i + "_Character", chosenCharacters[i]);
            PlayerPrefs.SetString("Player" + i + "_Name", chosenNames[i]);
        }

        // The scene that matches the selected game mode
        string sceneName = null;
        if (gameModeDropdown != null)
        {
            int mode = gameModeDropdown.value;
            PlayerPrefs.SetInt("GameMode", mode);

            if (gameSceneNames != null && mode >= 0 && mode < gameSceneNames.Length)
                sceneName = gameSceneNames[mode];
        }

        StartCoroutine(sceneChangerScript.Delay(
            "play", chosenCharacters, chosenNames, playerCount, sceneName));
    }
}