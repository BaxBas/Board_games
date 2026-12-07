using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TurnManagerScript : MonoBehaviour
{
    [SerializeField] private float delayBetweenTurns = 0.5f;
    [SerializeField] private CameraFollowScript cameraFollow;

    [Header("Win screen")]
    [SerializeField] private WinScreenScript winScreen;
    [Tooltip("The game ends once this many players have reached the final tile.")]
    [SerializeField] private int winnersNeeded = 3;

    [Header("Stuck dice")]
    [Tooltip("Seconds without landing on a side before the dice counts as stuck.")]
    [SerializeField] private float stuckTimeout = 5f;
    [Tooltip("If on, a stuck dice is re-rolled automatically. If off, the player re-clicks it.")]
    [SerializeField] private bool autoRerollWhenStuck = false;

    private DiceRollScript dice;
    private List<PlayerMovementScript> players;
    private readonly List<PlayerMovementScript> finishedPlayers = new List<PlayerMovementScript>();

    public int CurrentPlayerIndex { get; private set; } = 0;

    // Passes the index of the player whose turn it is.
    public event Action<int> OnTurnStarted;
    // Fired when the dice is stuck, so a UI can show "Dice stuck - click it to roll again".
    public event Action OnDiceStuck;

    void Awake()
    {
        dice = FindFirstObjectByType<DiceRollScript>();
    }

    public void StartGame(List<PlayerMovementScript> spawnedPlayers)
    {
        players = spawnedPlayers;
        StartCoroutine(GameLoop());
    }

    private IEnumerator GameLoop()
    {
        CurrentPlayerIndex = 0;
        finishedPlayers.Clear();
        int needed = Mathf.Min(winnersNeeded, players.Count);

        while (finishedPlayers.Count < needed)
        {
            PlayerMovementScript player = players[CurrentPlayerIndex];

            // Players who already reached the final tile no longer roll
            if (player.HasFinished)
            {
                CurrentPlayerIndex = (CurrentPlayerIndex + 1) % players.Count;
                continue;
            }

            OnTurnStarted?.Invoke(CurrentPlayerIndex);

            // 1. Wait for the current player to click the dice (camera on the dice)
            if (cameraFollow != null) cameraFollow.FollowDice(dice.transform);
            dice.isRolling = false;
            dice.canReroll = false;
            dice.inputEnabled = true;
            yield return new WaitUntil(() => dice.isRolling);
            dice.inputEnabled = false;               // no clicking while it rolls

            // 2. Wait for it to land, handling a stuck dice
            yield return WaitForLanding();

            // 3. Move the current player (camera switches to them)
            if (cameraFollow != null) cameraFollow.FollowPlayer(player.transform);
            if (int.TryParse(dice.diceFaceNumb, out int steps))
                player.MoveSteps(steps);
            else
                Debug.LogError("Could not read dice number from: " + dice.diceFaceNumb);

            yield return new WaitUntil(() => !player.IsMoving);
            yield return new WaitForSeconds(delayBetweenTurns);

            // 4. Did they reach the final tile? Record their place.
            if (player.HasFinished && !finishedPlayers.Contains(player))
                finishedPlayers.Add(player);

            // 5. Next player
            CurrentPlayerIndex = (CurrentPlayerIndex + 1) % players.Count;
        }

        // Enough players have finished: show the results
        dice.inputEnabled = false;

        List<string> names = new List<string>();
        foreach (PlayerMovementScript p in finishedPlayers)
            names.Add(p.PlayerName);

        if (winScreen != null)
            winScreen.Show(names);
        else
            Debug.LogWarning("TurnManager: no WinScreenScript assigned.");
    }

    private bool HasLanded()
    {
        return dice.isLanded && dice.hasMoved && !string.IsNullOrEmpty(dice.diceFaceNumb);
    }

    private IEnumerator WaitForLanding()
    {
        while (true)
        {
            int rollId = dice.rollCount;

            // A landing only counts once the dice has actually moved this roll
            float timer = 0f;

            while (!HasLanded() && timer < stuckTimeout)
            {
                timer += Time.deltaTime;
                yield return null;
            }

            if (HasLanded()) yield break;       // landed normally

            // Stuck
            OnDiceStuck?.Invoke();

            if (autoRerollWhenStuck)
            {
                dice.RollDice();
                continue;
            }

            // Let the player click the dice again
            dice.canReroll = true;
            dice.inputEnabled = true;
            yield return new WaitUntil(() => dice.rollCount != rollId || HasLanded());
            dice.canReroll = false;
            dice.inputEnabled = false;

            if (dice.rollCount == rollId && HasLanded())
                yield break;                    // it settled on its own while waiting
            // otherwise the player re-rolled, so loop and wait again
        }
    }
}