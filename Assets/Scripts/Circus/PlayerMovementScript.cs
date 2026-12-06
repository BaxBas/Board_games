using System.Collections;
using UnityEngine;

public class PlayerMovementScript : MonoBehaviour
{
    [Header("Board")]
    [Tooltip("Tiles in walking order. Tile 0 is the one the spawn point sits on.")]
    [SerializeField] private Transform[] tiles;
    [Tooltip("Offset so the player stands on top of the tile, not inside it.")]
    [SerializeField] private Vector3 tileOffset = Vector3.zero;

    [Header("Movement")]
    [SerializeField] private float moveSpeed = 2f;
    [SerializeField] private bool loopBoard = true;
    [Tooltip("Turn the character towards the next tile. Turn off if you use flat sprites.")]
    [SerializeField] private bool rotateToFaceTile = true;

    [Header("Animation")]
    [SerializeField] private Animator animator;
    [SerializeField] private string walkingBool = "walk";
    [SerializeField] private string idleBool = "idle";

    public int CurrentTileIndex { get; private set; } = 0;
    public bool IsMoving { get; private set; } = false;

    void Awake()
    {
        if (animator == null)
            animator = GetComponentInChildren<Animator>();
    }

    // Call this when the player is spawned, if tiles are assigned at runtime.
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

        StartCoroutine(MoveRoutine(steps));
    }

    private IEnumerator MoveRoutine(int steps)
    {
        IsMoving = true;
        SetWalking(true);

        for (int i = 0; i < steps; i++)
        {
            int next = CurrentTileIndex + 1;

            if (next >= tiles.Length)
            {
                if (!loopBoard) break;   // stop at the last tile
                next = 0;
            }

            Vector3 target = tiles[next].position + tileOffset;
            yield return MoveTo(target);

            CurrentTileIndex = next;
        }

        SetWalking(false);
        IsMoving = false;
    }

    private IEnumerator MoveTo(Vector3 target)
    {
        // Face the direction of travel (only around the Y axis, good for 2.5D).
        Vector3 dir = target - transform.position;
        dir.y = 0f;
        if (rotateToFaceTile && dir.sqrMagnitude > 0.001f)
            transform.rotation = Quaternion.LookRotation(dir);

        while ((transform.position - target).sqrMagnitude > 0.0001f)
        {
            transform.position = Vector3.MoveTowards(
                transform.position, target, moveSpeed * Time.deltaTime);
            yield return null;
        }

        transform.position = target;
    }

    private void SetWalking(bool walking)
    {
        if (animator == null) return;
        animator.SetBool(walkingBool, walking);
        animator.SetBool(idleBool, !walking);
    }
}