using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TurnManagerScript : MonoBehaviour
{
    [SerializeField] private float delayBetweenTurns = 0.5f;
    [SerializeField] private CameraFollowScript cameraFollow;

    private DiceRollScript dice;
    private List<PlayerMovementScript> players;

    public int CurrentPlayerIndex { get; private set; } = 0;

    // Subscribe to this for a "Player X's turn" UI. Passes the index of the player whose turn it is.
    public event Action<int> OnTurnStarted;

    void Awake()
    {
        dice = FindFirstObjectByType<DiceRollScript>();
    }

    // Players take turns in the order of the list.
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
            dice.enabled = true;
            yield return new WaitUntil(() => dice.isRolling);
            dice.enabled = false;               // no clicking while it rolls

            // 2. Wait for it to land (short delay so a stale isLanded is ignored)
            yield return new WaitForSeconds(0.2f);
            yield return new WaitUntil(() => dice.isLanded);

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
}