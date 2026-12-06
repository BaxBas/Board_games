using UnityEngine;

public class CameraFollowScript : MonoBehaviour
{
    [Tooltip("How quickly the camera catches up. Lower = snappier.")]
    [SerializeField] private float smoothTime = 0.35f;
    [Tooltip("Extra offset added when following a player (on top of the starting camera offset).")]
    [SerializeField] private Vector3 playerExtraOffset = Vector3.zero;

    private Transform target;
    private Vector3 targetOffset;
    private Vector3 baseOffset;
    private Vector3 velocity;

    void Start()
    {
        // Use the way the camera is placed in the scene (relative to the dice) as the default view.
        DiceRollScript dice = FindFirstObjectByType<DiceRollScript>();
        baseOffset = dice != null
            ? transform.position - dice.transform.position
            : new Vector3(0f, 5f, -5f);

        targetOffset = baseOffset;
    }

    public void FollowDice(Transform dice)
    {
        target = dice;
        targetOffset = baseOffset;
    }

    public void FollowPlayer(Transform player)
    {
        target = player;
        targetOffset = baseOffset + playerExtraOffset;
    }

    void LateUpdate()
    {
        if (target == null) return;

        transform.position = Vector3.SmoothDamp(
            transform.position, target.position + targetOffset, ref velocity, smoothTime);
    }
}