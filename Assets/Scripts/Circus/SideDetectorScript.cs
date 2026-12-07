using UnityEngine;

public class SideDetectorScript : MonoBehaviour
{
    DiceRollScript diceRollScript;

    void Awake()
    {
        diceRollScript = FindFirstObjectByType<DiceRollScript>();
    }

    private void OnTriggerStay(Collider other)
    {
        if (diceRollScript == null)
        {
            Debug.LogError("DiceRollScript not found in the scene.");
            return;
        }

        Rigidbody diceRb = diceRollScript.GetComponent<Rigidbody>();

        bool stopped = diceRb.IsSleeping() ||
                       (diceRb.linearVelocity.sqrMagnitude < 0.01f &&
                        diceRb.angularVelocity.sqrMagnitude < 0.01f);

        //Debug.Log($"[SideDetector] other={other.name} stopped={stopped} " +
        //          $"v={diceRb.linearVelocity.sqrMagnitude:F4} " +
        //          $"w={diceRb.angularVelocity.sqrMagnitude:F4}", this);

        if (stopped && diceRollScript.hasMoved)
        {
            diceRollScript.isLanded = true;
            diceRollScript.diceFaceNumb = other.name;
        }
        else
        {
            diceRollScript.isLanded = false;
        }
    }
}
