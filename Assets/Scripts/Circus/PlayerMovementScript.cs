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

    public bool HasFinished => tiles != null && tiles.Length > 0 &&
                               CurrentTileIndex >= tiles.Length - 1;

    public string PlayerName
    {
        get
        {
            NameScript n = GetComponent<NameScript>();
            return n != null ? n.PlayerName : name;
        }
    }

    void Awake()
    {
        if (animator == null)
            animator = GetComponentInChildren<Animator>();
        if (spriteRenderer == null)
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();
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

            if (next >= tiles.Length) break;   // reached the final tile, stop here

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