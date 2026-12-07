using UnityEngine;

public class DiceRollScript : MonoBehaviour
{
    Rigidbody rb;
    Vector3 pos;
    [SerializeField] private float maxRandForce, startRollingForce;
    float forceX, forceY, forceZ;
    public string diceFaceNumb;
    public bool isLanded = false;
    public bool firstThrow = false;
    public bool isRolling = false;
    public int rollCount = 0;
    public bool canReroll = false;
    public bool hasMoved = false;
    public bool inputEnabled = true;
    public bool isPaused = false;

    void Awake()
    {
        Initialize();
    }

    private void Initialize()
    {
        rb = GetComponent<Rigidbody>();
        rb.isKinematic = true;
        pos = transform.position;
        transform.rotation = Random.rotation;
    }

    
    void Update()
    {
        if (!inputEnabled || isPaused) return;
        if (!inputEnabled) return;
        if (rb != null)
            if (Input.GetMouseButtonDown(0) && (isLanded || !firstThrow || canReroll))
            {
                Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
                RaycastHit hit;
                if(Physics.Raycast(ray, out hit))
                    if(hit.collider != null && 
                        hit.collider.gameObject == this.gameObject)
                    {
                      if(!firstThrow)
                          firstThrow = true;

                        RollDice();
                    }
            }
    }

    void FixedUpdate()
    {
        if (isRolling && !hasMoved && rb != null && !rb.isKinematic &&
            rb.linearVelocity.sqrMagnitude > 0.05f)
            hasMoved = true;
    }

    public void RollDice()
    {
        rollCount++;
        isLanded = false;
        hasMoved = false;
        diceFaceNumb = "";
        firstThrow = true;
        isRolling = true;
        rb.isKinematic = false;
        forceX = Random.Range(0, maxRandForce);
        forceY = Random.Range(0, maxRandForce);
        forceZ = Random.Range(0, maxRandForce);
        rb.AddForce(Vector3.up * Random.Range(800, startRollingForce));
        rb.AddTorque(forceX, forceY, forceZ);
    }

    public void ResetDice()
    {
        rb.isKinematic = true;
        firstThrow = false;
        isLanded = false;
        isRolling = false;
        transform.position = pos;
    }
}
