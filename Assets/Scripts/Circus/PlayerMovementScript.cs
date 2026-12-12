using System.Collections;
using UnityEngine;

public class PlayerMovementScript : MonoBehaviour
{
    private enum TileType { Normal, Good, Bad, Skip }

    [Header("Board")]
    [Tooltip("Tiles in walking order. Tile 0 is the one the spawn point sits on.")]
    [SerializeField] private Transform[] tiles;
    [Tooltip("Offset so the player stands on top of the tile, not inside it.")]
    [SerializeField] private Vector3 tileOffset = Vector3.zero;

    [Header("Tile effects")]
    [SerializeField] private int goodTileSteps = 2;      // forward
    [SerializeField] private int badTileSteps = 4;       // backward
    [Tooltip("Pause on the tile before the boost or setback happens.")]
    [SerializeField] private float effectPause = 0.4f;
    [Tooltip("A tile is good or bad if its material name contains these words (not case sensitive).")]
    [SerializeField] private string goodMaterialKeyword = "good";
    [SerializeField] private string badMaterialKeyword = "bad";

    [Header("Movement")]
    [SerializeField] private float moveSpeed = 2f;
    [Tooltip("Turn the character towards the next tile. Turn off if you use flat sprites.")]
    [SerializeField] private bool rotateToFaceTile = true;

    [Header("Sprite Flipping")]
    [Tooltip("Flip the sprite to face the direction it walks, as seen from the camera.")]
    [SerializeField] private bool flipSprite = true;
    [Tooltip("Tick if the sprite artwork faces right by default. Untick if it faces left.")]
    [SerializeField] private bool spriteFacesRight = true;
    [SerializeField] private SpriteRenderer spriteRenderer;

    [Header("Animation")]
    [SerializeField] private Animator animator;
    [SerializeField] private string walkingBool = "walking";
    [SerializeField] private string idleBool = "idle";

    public int CurrentTileIndex { get; private set; } = 0;
    public bool IsMoving { get; private set; } = false;

    // Turns left to roll a way out of jail. 0 = not in jail.
    public int JailTurnsRemaining { get; private set; } = 0;
    public bool IsInJail => JailTurnsRemaining > 0;

    // Free question skips collected from skip tiles (quiz scene)
    public int FreeSkips { get; private set; } = 0;
    public void UseFreeSkip() { if (FreeSkips > 0) FreeSkips--; }

    // How many times this player has landed on a bad tile
    public int BadTileCount { get; private set; } = 0;

    // Laps completed = how many times the player has reached the first tile (quiz scene only)
    public int LapsCompleted { get; private set; } = 0;

    // Circus: reaching the last tile. Quiz scene (looping board): reaching the first tile enough times.
    public bool HasFinished
    {
        get
        {
            if (tiles == null || tiles.Length == 0) return false;
            if (quiz != null) return LapsCompleted >= quiz.lapsToWin;
            return CurrentTileIndex >= tiles.Length - 1;
        }
    }

    public string PlayerName
    {
        get
        {
            NameScript n = GetComponent<NameScript>();
            return n != null ? n.PlayerName : name;
        }
    }

    // Only exists in the quiz scene. If it's there, good tiles ask a question instead of boosting.
    private QuizScript quiz;

    void Awake()
    {
        quiz = FindFirstObjectByType<QuizScript>();

        if (animator == null)
            animator = GetComponentInChildren<Animator>();
        if (spriteRenderer == null)
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();
    }

    // Call this when the player is spawned.
    public void Setup(Transform[] boardTiles, Vector3 offsetFromTile, int startIndex = 0)
    {
        tiles = boardTiles;
        tileOffset = offsetFromTile;
        CurrentTileIndex = startIndex;
    }

    // Call this with the rolled number.
    public void MoveSteps(int steps)
    {
        if (IsMoving || steps <= 0 || tiles == null || tiles.Length == 0)
            return;

        // In jail: only a 1 or 6 frees the player (and they move that number).
        // Any other roll uses up one attempt and the player stays where they are.
        if (IsInJail)
        {
            if (System.Array.IndexOf(quiz.jailEscapeRolls, steps) >= 0)
            {
                JailTurnsRemaining = 0;
            }
            else
            {
                JailTurnsRemaining--;
                return;
            }
        }

        StartCoroutine(MoveRoutine(steps));
    }

    private IEnumerator MoveRoutine(int steps)
    {
        IsMoving = true;
        SetWalking(true);

        // The rolled number
        yield return WalkTiles(steps);

        // Good / bad tile effect (not applied on the final tile, and not chained)
        if (!HasFinished)
        {
            TileType type = GetTileType(tiles[CurrentTileIndex]);

            if (quiz != null)
            {
                // Quiz scene: good tile = question, wrong answer = jail
                yield return QuizRoutine(type);
            }
            else if (type == TileType.Good || type == TileType.Bad)
            {
                if (type == TileType.Bad) BadTileCount++;

                SetWalking(false);
                yield return new WaitForSeconds(effectPause);
                SetWalking(true);

                yield return WalkTiles(type == TileType.Good ? goodTileSteps : -badTileSteps);
            }
        }

        SetWalking(false);
        IsMoving = false;
    }

    // Quiz scene: landing on a good tile asks a question. Right = nothing happens, the turn just ends.
    // Wrong = dash straight to the jail tile and lose points (counted like a bad tile: 3 points each).
    private IEnumerator QuizRoutine(TileType type)
    {
        Debug.Log("[Quiz] " + PlayerName + " landed on a " + type + " tile (tile " + CurrentTileIndex + ")");

        // Skip tile: collect a free skip
        if (type == TileType.Skip)
        {
            SetWalking(false);
            yield return new WaitForSeconds(effectPause);
            FreeSkips += quiz.skipsPerTile;
            yield break;
        }

        if (type != TileType.Good) yield break;

        SetWalking(false);
        yield return new WaitForSeconds(effectPause);

        bool correct = true;
        yield return quiz.AskQuestion(this, result => correct = result);

        if (correct) yield break;

        BadTileCount++;

        int jail = FindJailTileIndex();
        if (jail < 0)
        {
            Debug.LogWarning("PlayerMovementScript: no jail (bad) tile found on the board.");
            yield break;
        }

        JailTurnsRemaining = quiz.jailTurns;

        if (jail != CurrentTileIndex)
        {
            SetWalking(true);
            yield return MoveStraightTo(tiles[jail].position + tileOffset, quiz.jailMoveDuration);
            CurrentTileIndex = jail;
        }
    }

    // Moves in a straight line to the target in a fixed time, ignoring the tiles in between
    private IEnumerator MoveStraightTo(Vector3 target, float duration)
    {
        Vector3 start = transform.position;

        Vector3 dir = target - start;
        dir.y = 0f;
        if (rotateToFaceTile && dir.sqrMagnitude > 0.001f)
            transform.rotation = Quaternion.LookRotation(dir);
        FlipTowards(dir);

        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            transform.position = Vector3.Lerp(start, target, t / duration);
            yield return null;
        }

        transform.position = target;
    }

    // The jail is the first tile with the bad material
    private int FindJailTileIndex()
    {
        for (int i = 0; i < tiles.Length; i++)
            if (GetTileType(tiles[i]) == TileType.Bad)
                return i;

        return -1;
    }

    // Walks tile by tile. Positive = forward, negative = backward. Stops at the board ends.
    private IEnumerator WalkTiles(int amount)
    {
        int direction = amount > 0 ? 1 : -1;

        for (int i = 0; i < Mathf.Abs(amount); i++)
        {
            int next = CurrentTileIndex + direction;

            if (quiz != null)
                next = (next % tiles.Length + tiles.Length) % tiles.Length;   // the board loops
            else if (next < 0 || next >= tiles.Length)
                break;

            yield return MoveTo(tiles[next].position + tileOffset);
            CurrentTileIndex = next;

            // Quiz scene: every arrival at the first tile is a finished lap
            if (quiz != null && direction > 0 && next == 0)
            {
                LapsCompleted++;
                if (HasFinished) break;     // last lap done: stop right on the first tile
            }
        }
    }

    private TileType GetTileType(Transform tile)
    {
        Renderer r = tile.GetComponentInChildren<Renderer>();
        if (r != null && r.sharedMaterial != null)
        {
            string matName = r.sharedMaterial.name.ToLower();

            // Skip tile (quiz scene only)
            if (quiz != null && !string.IsNullOrEmpty(quiz.skipMaterialKeyword) &&
                matName.Contains(quiz.skipMaterialKeyword.ToLower()))
                return TileType.Skip;

            if (!string.IsNullOrEmpty(goodMaterialKeyword) && matName.Contains(goodMaterialKeyword.ToLower()))
                return TileType.Good;
            if (!string.IsNullOrEmpty(badMaterialKeyword) && matName.Contains(badMaterialKeyword.ToLower()))
                return TileType.Bad;
        }

        return TileType.Normal;
    }

    private IEnumerator MoveTo(Vector3 target)
    {
        // Face the direction of travel (only around the Y axis, good for 2.5D).
        Vector3 dir = target - transform.position;
        dir.y = 0f;
        if (rotateToFaceTile && dir.sqrMagnitude > 0.001f)
            transform.rotation = Quaternion.LookRotation(dir);

        FlipTowards(dir);

        while ((transform.position - target).sqrMagnitude > 0.0001f)
        {
            transform.position = Vector3.MoveTowards(
                transform.position, target, moveSpeed * Time.deltaTime);
            yield return null;
        }

        transform.position = target;
    }

    // Flips the sprite depending on whether the move goes right or left on the screen.
    private void FlipTowards(Vector3 worldDir)
    {
        if (!flipSprite || spriteRenderer == null || Camera.main == null) return;

        Vector3 camRight = Camera.main.transform.right;
        camRight.y = 0f;
        float side = Vector3.Dot(worldDir.normalized, camRight.normalized);

        // Moving mostly towards/away from the camera: keep the current facing.
        if (Mathf.Abs(side) < 0.2f) return;

        bool movingRight = side > 0f;
        spriteRenderer.flipX = spriteFacesRight ? !movingRight : movingRight;
    }

    private void SetWalking(bool walking)
    {
        if (animator == null) return;
        animator.SetBool(walkingBool, walking);
        animator.SetBool(idleBool, !walking);
    }
}