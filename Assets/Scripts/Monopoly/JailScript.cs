using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

// Everything about jail in one place: the rules, who is in jail, sending a player there,
// the escape roll, and the "Roll 1 or 6 to get free" message. Put this in the quiz scene only.
public class JailScript : MonoBehaviour
{
    [Header("Rules")]
    [Tooltip("Turns a jailed player gets to roll their way out. After this they're free on the next turn.")]
    public int jailTurns = 3;
    [Tooltip("Rolls that free a player from jail.")]
    public int[] jailEscapeRolls = { 1, 6 };
    [Tooltip("How long the straight dash to the jail tile takes, in seconds. 0 = instant.")]
    public float jailMoveDuration = 0.3f;
    [Tooltip("The jail is the first tile whose material name contains this word (not case sensitive).")]
    public string jailMaterialKeyword = "bad";

    [Header("Message")]
    [Tooltip("The 'Roll 1 or 6 to get free' text.")]
    [SerializeField] private TMP_Text jailText;
    [Tooltip("Optional: a panel around the text. If set, the whole panel is shown and hidden. Must NOT be the object this script is on.")]
    [SerializeField] private GameObject jailPanel;

    // Turns each jailed player has left. A player with 0 (or no entry) is free.
    private readonly Dictionary<PlayerMovementScript, int> turnsLeft =
        new Dictionary<PlayerMovementScript, int>();

    private PlayerMovementScript hintPlayer;
    private bool warningShown = false;

    private GameObject MessageObject =>
        jailPanel != null ? jailPanel : (jailText != null ? jailText.gameObject : null);

    void Awake()
    {
        GameObject message = MessageObject;
        if (message != null)
            message.SetActive(false);
    }

    void Update()
    {
        UpdateMessage();
    }

    // ---------- State ----------

    public bool IsInJail(PlayerMovementScript player)
    {
        return turnsLeft.TryGetValue(player, out int left) && left > 0;
    }

    public int TurnsRemaining(PlayerMovementScript player)
    {
        return turnsLeft.TryGetValue(player, out int left) ? left : 0;
    }

    // ---------- Sending a player to jail ----------

    // Puts the player in jail and dashes them to the jail tile in a straight line.
    public IEnumerator SendToJail(PlayerMovementScript player)
    {
        int jailTile = FindJailTileIndex(player.Tiles);
        if (jailTile < 0)
        {
            Debug.LogWarning("JailScript: no jail tile found (no tile material contains \"" +
                             jailMaterialKeyword + "\").");
            yield break;
        }

        turnsLeft[player] = jailTurns;

        if (player.CurrentTileIndex != jailTile)
            yield return player.DashToTile(jailTile, jailMoveDuration);
    }

    private int FindJailTileIndex(Transform[] tiles)
    {
        if (tiles == null || string.IsNullOrEmpty(jailMaterialKeyword)) return -1;

        string keyword = jailMaterialKeyword.ToLower();

        for (int i = 0; i < tiles.Length; i++)
        {
            Renderer r = tiles[i].GetComponentInChildren<Renderer>();
            if (r != null && r.sharedMaterial != null &&
                r.sharedMaterial.name.ToLower().Contains(keyword))
                return i;
        }

        return -1;
    }

    // ---------- The escape roll ----------

    // Call this with the rolled number before moving the player.
    // Returns true if the player may move: they're not in jail, or this roll freed them.
    // Returns false if they stay in jail (the attempt is used up).
    public bool CanMove(PlayerMovementScript player, int roll)
    {
        if (!IsInJail(player)) return true;

        if (System.Array.IndexOf(jailEscapeRolls, roll) >= 0)
        {
            turnsLeft[player] = 0;      // rolled a way out: free, and they move that number
            return true;
        }

        turnsLeft[player]--;            // failed: one attempt used
        return false;
    }

    // ---------- The message ----------

    // Show the jail message while this player is about to roll (only visible if they're in jail)
    public void ShowHint(PlayerMovementScript player)
    {
        hintPlayer = player;
    }

    public void HideHint()
    {
        hintPlayer = null;
    }

    private void UpdateMessage()
    {
        bool show = hintPlayer != null && IsInJail(hintPlayer);
        GameObject message = MessageObject;

        if (show && !warningShown)
        {
            if (message == null)
            {
                Debug.LogWarning("JailScript: a jailed player is rolling, but Jail Text / Jail Panel is not assigned.");
                warningShown = true;
            }
            else if (message.transform.parent != null && !message.transform.parent.gameObject.activeInHierarchy)
            {
                Debug.LogWarning("JailScript: the jail message can't show because its parent object is inactive.");
                warningShown = true;
            }
        }

        if (message == null) return;

        if (message.activeSelf != show)
            message.SetActive(show);

        if (show && jailText != null)
        {
            int left = TurnsRemaining(hintPlayer);
            string rolls = jailEscapeRolls != null && jailEscapeRolls.Length > 0
                ? string.Join(" or ", jailEscapeRolls)
                : "1 or 6";

            jailText.text = "Roll " + rolls + " to get free (" + left +
                            (left == 1 ? " turn" : " turns") + " remaining in jail)";
        }
    }
}