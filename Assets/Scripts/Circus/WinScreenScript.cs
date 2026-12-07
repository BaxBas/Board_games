using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class WinScreenScript : MonoBehaviour
{
    [System.Serializable]
    public class PlaceUI
    {
        [Tooltip("The parent object holding this place's name and points. Hidden if there's no player for it.")]
        public GameObject group;
        public TMP_Text nameText;
        public TMP_Text pointsText;
    }

    [Tooltip("The win screen object that gets switched on. Keep it a different object from the one this script is on.")]
    [SerializeField] private GameObject winScreenPanel;

    [SerializeField] private PlaceUI first;
    [SerializeField] private PlaceUI second;
    [SerializeField] private PlaceUI third;

    void Awake()
    {
        if (winScreenPanel != null)
            winScreenPanel.SetActive(false);
    }

    // Lists are in ranking order: [0] = 1st, [1] = 2nd, [2] = 3rd. Extra players are ignored.
    public void Show(List<string> names, List<int> points)
    {
        ShowPlace(first, names, points, 0);
        ShowPlace(second, names, points, 1);
        ShowPlace(third, names, points, 2);

        if (winScreenPanel != null)
            winScreenPanel.SetActive(true);
    }

    private void ShowPlace(PlaceUI place, List<string> names, List<int> points, int index)
    {
        bool hasPlayer = index < names.Count;

        // No player for this place (for example the 3rd with 2 players): hide the whole group
        if (place.group != null)
            place.group.SetActive(hasPlayer);

        if (!hasPlayer) return;

        if (place.nameText != null) place.nameText.text = names[index];
        if (place.pointsText != null) place.pointsText.text = points[index].ToString();
    }
}