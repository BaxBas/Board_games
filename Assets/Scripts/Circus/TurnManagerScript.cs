using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;

public class TurnManagerScript : MonoBehaviour
{
    [SerializeField] private float delayBetweenTurns = 0.5f;
    [SerializeField] private CameraFollowScript cameraFollow;

    [Header("Points")]
    [SerializeField] private int startingPoints = 100;
    [SerializeField] private float secondsPerPenalty = 30f;
    [SerializeField] private int pointsLostPerPenalty = 5;
    [SerializeField] private int pointsLostPerBadTile = 3;

    [Header("Turn display")]
    [Tooltip("Shows the current player's time as mm:ss.")]
    [SerializeField] private TMP_Text timerText;
    [Tooltip("Shows the current player's bad tile count. If empty, it's added under the timer text.")]
    [SerializeField] private TMP_Text badTileText;

    [Tooltip("The jail message text.")]
    [SerializeField] private TMP_Text jailText;
    [Tooltip("Optional: a panel around the jail text. If set, the whole panel is shown and hidden. Keep it inactive in the scene.")]
    [SerializeField] private GameObject jailPanel;

    [Header("Leaderboard")]
    [Tooltip("Name the scores are saved under. Use \"Circus\" in the circus scene and \"Monopoly\" in the other one.")]
    [SerializeField] private string leaderboardGameMode = "Circus";

    [Tooltip("Shows the current player's lap, like 'Lap 2/5'. Only used in the scene with a quiz (looping board).")]
    [SerializeField] private TMP_Text lapText;

    [Header("Counter label")]
    [Tooltip("Label used in the scene without a quiz (circus).")]
    [SerializeField] private string badTilesLabel = "Bad tiles";
    [Tooltip("Label used in the scene with a quiz (monopoly).")]
    [SerializeField] private string wrongAnswersLabel = "Wrong answers";

    [Header("Win screen")]
    [SerializeField] private WinScreenScript winScreen;

    [Header("Stuck dice")]
    [Tooltip("Seconds without landing on a side before the dice counts as stuck.")]
    [SerializeField] private float stuckTimeout = 5f;
    [Tooltip("If on, a stuck dice is re-rolled automatically. If off, the player re-clicks it.")]
    [SerializeField] private bool autoRerollWhenStuck = false;

    private class PlayerStats
    {
        public float time;          // seconds spent on this player's own turns
        public bool finished;
        public int finishOrder;     // 0 = first to finish
        public int points;
    }

    private DiceRollScript dice;
    private List<PlayerMovementScript> players;
    private List<PlayerStats> stats;
    private bool timing = false;
    private bool showJailHint = false;
    private bool jailWarningShown = false;
    private QuizScript quiz;
    private int finishedCount = 0;

    public int CurrentPlayerIndex { get; private set; } = 0;

    // Passes the index of the player whose turn it is.
    public event Action<int> OnTurnStarted;
    // Fired when the dice is stuck, so a UI can show "Dice stuck - click it to roll again".
    public event Action OnDiceStuck;

    void Awake()
    {
        dice = FindFirstObjectByType<DiceRollScript>();
        quiz = FindFirstObjectByType<QuizScript>();
    }

    void Update()
    {
        if (players == null || stats == null) return;

        // Only the current player's clock runs, and only during their own turn
        if (timing)
            stats[CurrentPlayerIndex].time += Time.deltaTime;

        UpdateTurnDisplay();
        UpdateJailText();
    }

    public void StartGame(List<PlayerMovementScript> spawnedPlayers)
    {
        players = spawnedPlayers;
        stats = new List<PlayerStats>();
        foreach (PlayerMovementScript p in players)
            stats.Add(new PlayerStats { points = startingPoints });

        StartCoroutine(GameLoop());
    }

    private IEnumerator GameLoop()
    {
        CurrentPlayerIndex = 0;
        finishedCount = 0;

        // The game ends when every player has reached the final tile
        while (finishedCount < players.Count)
        {
            PlayerMovementScript player = players[CurrentPlayerIndex];
            PlayerStats playerStats = stats[CurrentPlayerIndex];

            // Players who already reached the final tile no longer roll
            if (playerStats.finished)
            {
                CurrentPlayerIndex = (CurrentPlayerIndex + 1) % players.Count;
                continue;
            }

            OnTurnStarted?.Invoke(CurrentPlayerIndex);
            timing = true;

            // 1. Wait for the current player to click the dice (camera on the dice)
            if (cameraFollow != null) cameraFollow.FollowDice(dice.transform);
            showJailHint = true;
            dice.isRolling = false;
            dice.canReroll = false;
            dice.inputEnabled = true;
            yield return new WaitUntil(() => dice.isRolling);
            dice.inputEnabled = false;          // no clicking while it rolls

            // 2. Wait for it to land, handling a stuck dice
            yield return WaitForLanding();

            // 3. Move the current player (camera switches to them)
            showJailHint = false;
            if (cameraFollow != null) cameraFollow.FollowPlayer(player.transform);
            if (int.TryParse(dice.diceFaceNumb, out int steps))
                player.MoveSteps(steps);
            else
                Debug.LogError("Could not read dice number from: " + dice.diceFaceNumb);

            yield return new WaitUntil(() => !player.IsMoving);
            timing = false;                     // their turn is over

            // 4. Did they reach the final tile? Lock in their points.
            if (player.HasFinished)
            {
                playerStats.finished = true;
                playerStats.finishOrder = finishedCount;
                playerStats.points = CalculatePoints(playerStats, player);
                finishedCount++;
            }

            yield return new WaitForSeconds(delayBetweenTurns);

            // 5. Next player
            CurrentPlayerIndex = (CurrentPlayerIndex + 1) % players.Count;
        }

        // Everyone has finished: switch the dice off completely so it can't be clicked any more
        dice.inputEnabled = false;
        dice.enabled = false;

        // Rank by points, ties go to whoever finished first

        List<int> ranking = Enumerable.Range(0, players.Count)
            .OrderByDescending(i => stats[i].points)
            .ThenBy(i => stats[i].finishOrder)
            .ToList();

        List<string> names = ranking.Select(i => players[i].PlayerName).ToList();
        List<int> points = ranking.Select(i => stats[i].points).ToList();

        // Save everyone's result for the leaderboard
        List<LeaderboardStorage.Entry> entries = new List<LeaderboardStorage.Entry>();
        foreach (int i in ranking)
        {
            entries.Add(new LeaderboardStorage.Entry
            {
                playerName = players[i].PlayerName,
                points = stats[i].points,
                badTiles = players[i].BadTileCount,
                timeSeconds = stats[i].time
            });
        }
        LeaderboardStorage.AddResults(entries, leaderboardGameMode);

        if (winScreen != null)
            winScreen.Show(names, points);
        else
            Debug.LogWarning("TurnManager: no WinScreenScript assigned.");
    }

    // 100 points, minus 5 per full 30 seconds, minus 3 per bad tile, never below 0
    private int CalculatePoints(PlayerStats s, PlayerMovementScript player)
    {
        int fullPenalties = Mathf.FloorToInt(s.time / secondsPerPenalty);
        int points = startingPoints
                     - fullPenalties * pointsLostPerPenalty
                     - player.BadTileCount * pointsLostPerBadTile;
        return Mathf.Max(0, points);
    }

    private void UpdateTurnDisplay()
    {
        int seconds = Mathf.FloorToInt(stats[CurrentPlayerIndex].time);
        string time = (seconds / 60).ToString("00") + ":" + (seconds % 60).ToString("00");
        int bad = players[CurrentPlayerIndex].BadTileCount;

        // A scene with a QuizScript counts wrong answers, the other counts bad tiles
        string label = quiz != null ? wrongAnswersLabel : badTilesLabel;
        string badCount = label + ": " + bad;

        // Lap counter (only for the looping board in the quiz scene)
        if (lapText != null)
        {
            bool showLap = quiz != null;
            if (lapText.gameObject.activeSelf != showLap)
                lapText.gameObject.SetActive(showLap);

            if (showLap)
            {
                int lap = Mathf.Min(players[CurrentPlayerIndex].LapsCompleted + 1, quiz.lapsToWin);
                lapText.text = "Lap " + lap + "/" + quiz.lapsToWin;
            }
        }

        if (badTileText != null)
        {
            if (timerText != null) timerText.text = time;
            badTileText.text = badCount;
        }
        else if (timerText != null)
        {
            timerText.text = time + "\n" + badCount;
        }
    }

    private void UpdateJailText()
    {
        PlayerMovementScript current = players[CurrentPlayerIndex];
        bool show = showJailHint && current.IsInJail;

        // The panel (if there is one) is what gets switched on and off
        GameObject target = jailPanel != null
            ? jailPanel
            : (jailText != null ? jailText.gameObject : null);

        if (show && !jailWarningShown)
        {
            if (target == null)
            {
                Debug.LogWarning("TurnManager: a jailed player is rolling, but Jail Text / Jail Panel is not assigned.");
                jailWarningShown = true;
            }
            else if (target.transform.parent != null && !target.transform.parent.gameObject.activeInHierarchy)
            {
                Debug.LogWarning("TurnManager: the jail message can't show because its parent object is inactive.");
                jailWarningShown = true;
            }
        }

        if (target == null) return;

        if (target.activeSelf != show)
            target.SetActive(show);

        if (show && jailText != null)
        {
            int left = current.JailTurnsRemaining;
            string rolls = quiz != null && quiz.jailEscapeRolls.Length > 0
                ? string.Join(" or ", quiz.jailEscapeRolls)
                : "1 or 6";

            jailText.text = "Roll " + rolls + " to get free (" + left +
                            (left == 1 ? " turn" : " turns") + " remaining in jail)";
        }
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