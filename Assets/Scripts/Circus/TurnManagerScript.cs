using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TurnManagerScript : MonoBehaviour
{
    [SerializeField] private float delayBetweenTurns = 0.5f;
    [SerializeField] private CameraFollowScript cameraFollow;

    [Header("Stuck dice")]
    [Tooltip("Seconds without landing on a side before the dice counts as stuck.")]
    [SerializeField] private float stuckTimeout = 5f;
    [Tooltip("If on, a stuck dice is re-rolled automatically. If off, the player re-clicks it.")]
    [SerializeField] private bool autoRerollWhenStuck = false;

    private DiceRollScript dice;
    private List<PlayerMovementScript> players;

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

        while (true)
        {
            PlayerMovementScript player = players[CurrentPlayerIndex];
            OnTurnStarted?.Invoke(CurrentPlayerIndex);

            // 1. Wait for the current player to click the dice (camera on the dice)
            if (cameraFollow != null) cameraFollow.FollowDice(dice.transform);
            dice.isRolling = false;
            dice.canReroll = false;
            dice.enabled = true;
            yield return new WaitUntil(() => dice.isRolling);
            dice.enabled = false;               // no clicking while it rolls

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

            // 4. Next player
            CurrentPlayerIndex = (CurrentPlayerIndex + 1) % players.Count;
        }
    }

    private IEnumerator WaitForLanding()
    {
        while (true)
        {
            int rollId = dice.rollCount;

            // Short delay so a stale isLanded from the previous roll is ignored
            yield return new WaitForSeconds(0.2f);
            float timer = 0.2f;

            while (!dice.isLanded && timer < stuckTimeout)
            {
                timer += Time.deltaTime;
                yield return null;
            }

            if (dice.isLanded) yield break;     // landed normally

            // Stuck
            OnDiceStuck?.Invoke();

            if (autoRerollWhenStuck)
            {
                dice.RollDice();
                continue;
            }

            // Let the player click the dice again
            dice.canReroll = true;
            dice.enabled = true;
            yield return new WaitUntil(() => dice.rollCount != rollId || dice.isLanded);
            dice.canReroll = false;
            dice.enabled = false;

            if (dice.rollCount == rollId && dice.isLanded)
                yield break;                    // it settled on its own while waiting
            // otherwise the player re-rolled, so loop and wait again
        }
    }
}