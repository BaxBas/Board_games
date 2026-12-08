using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

// Shows a small info box next to the cursor while hovering a good or bad tile.
public class TileTooltipScript : MonoBehaviour
{
    [Header("Board")]
    [Tooltip("The parent object holding all the tiles.")]
    [SerializeField] private Transform tilesParent;
    [Tooltip("A tile is good or bad if its material name contains these words (not case sensitive). Same words as on the player prefab.")]
    [SerializeField] private string goodMaterialKeyword = "grass";
    [SerializeField] private string badMaterialKeyword = "bones";
    [SerializeField] private string normalMaterialKeyword = "cobblestone";
    [SerializeField] private string finishMaterialKeyword = "planks";

    [Header("Tooltip UI")]
    [Tooltip("The tooltip panel (inside a Screen Space - Overlay canvas). Must NOT be the object this script is on.")]
    [SerializeField] private RectTransform tooltipPanel;
    [SerializeField] private TMP_Text tooltipText;
    [SerializeField] private Vector2 screenOffset = new Vector2(20f, -20f);

    [Header("Messages")]
    [TextArea(2, 4)]
    [SerializeField] private string goodTileMessage = "Good tile\nMove forward 2 tiles.";
    [TextArea(2, 4)]
    [SerializeField] private string badTileMessage = "Bad tile\nMove back 4 tiles and lose 3 points.";
    [TextArea(2, 4)]
    [SerializeField] private string normalTileMessage = "Normal tile\nNothing happens when you step on it.";
    [TextArea(2, 4)]
    [SerializeField] private string finishTileMessage = "Finish tile\nFinish the game by reaching it.";

    private Camera cam;

    void Start()
    {
        cam = Camera.main;

        if (tooltipPanel != null)
        {
            // The top-left corner follows the cursor
            tooltipPanel.pivot = new Vector2(0f, 1f);

            // The tooltip itself must never block or catch the mouse
            CanvasGroup group = tooltipPanel.GetComponent<CanvasGroup>();
            if (group == null) group = tooltipPanel.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;
        }

        Hide();
    }

    void Update()
    {
        if (cam == null || tooltipPanel == null) return;

        // No tooltip while paused or while the mouse is over UI (buttons, panels)
        bool overUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
        if (Time.timeScale == 0f || overUI)
        {
            Hide();
            return;
        }

        Transform tile = GetHoveredTile();
        string message = tile != null ? GetMessage(tile) : null;

        if (message == null)
        {
            Hide();
            return;
        }

        Show(message);
    }

    // The closest tile under the cursor (players or the dice in front of it don't block this)
    // hovering the dice shows no tooltip.
    private Transform GetHoveredTile()
    {
        Ray ray = cam.ScreenPointToRay(Input.mousePosition);
        RaycastHit[] hits = Physics.RaycastAll(ray, 500f, ~0, QueryTriggerInteraction.Ignore);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        foreach (RaycastHit hit in hits)
        {
            // The cursor is on the dice (in front of any tile): no tooltip
            if (hit.collider.GetComponentInParent<DiceRollScript>() != null)
                return null;

            // Walk up until we reach a direct child of the tiles parent
            Transform t = hit.transform;
            while (t != null && t.parent != tilesParent)
                t = t.parent;

            if (t != null) return t;
        }

        return null;
    }

    // Returns the message for good/bad tiles, or null for normal tiles
    private string GetMessage(Transform tile)
    {
        Renderer r = tile.GetComponentInChildren<Renderer>();
        if (r == null || r.sharedMaterial == null) return null;

        string matName = r.sharedMaterial.name.ToLower();

        if (!string.IsNullOrEmpty(goodMaterialKeyword) && matName.Contains(goodMaterialKeyword.ToLower()))
            return goodTileMessage;
        if (!string.IsNullOrEmpty(badMaterialKeyword) && matName.Contains(badMaterialKeyword.ToLower()))
            return badTileMessage;
        if (!string.IsNullOrEmpty(normalMaterialKeyword) && matName.Contains(normalMaterialKeyword.ToLower()))
            return normalTileMessage;
        if (!string.IsNullOrEmpty(finishMaterialKeyword) && matName.Contains(finishMaterialKeyword.ToLower()))
            return finishTileMessage;

        return null;
    }

    private void Show(string message)
    {
        if (tooltipText != null) tooltipText.text = message;
        tooltipPanel.gameObject.SetActive(true);

        // Follow the cursor, but keep the whole box on screen
        Vector2 pos = (Vector2)Input.mousePosition + screenOffset;
        Vector2 size = Vector2.Scale(tooltipPanel.rect.size, tooltipPanel.lossyScale);

        pos.x = Mathf.Clamp(pos.x, 0f, Mathf.Max(0f, Screen.width - size.x));
        pos.y = Mathf.Clamp(pos.y, size.y, Screen.height);

        tooltipPanel.position = pos;
    }

    private void Hide()
    {
        if (tooltipPanel != null)
            tooltipPanel.gameObject.SetActive(false);
    }
}