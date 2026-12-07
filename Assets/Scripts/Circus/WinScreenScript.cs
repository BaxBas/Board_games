using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class WinScreenScript : MonoBehaviour
{
    [Tooltip("The win screen object that gets switched on. Keep it a different object from the one this script is on.")]
    [SerializeField] private GameObject winScreenPanel;

    [SerializeField] private TMP_Text firstPlaceText;
    [SerializeField] private TMP_Text secondPlaceText;
    [SerializeField] private TMP_Text thirdPlaceText;

    void Awake()
    {
        if (winScreenPanel != null)
            winScreenPanel.SetActive(false);
    }

    // Names in finishing order: [0] = 1st, [1] = 2nd, [2] = 3rd.
    public void Show(List<string> namesInOrder)
    {
        SetText(firstPlaceText, namesInOrder, 0);
        SetText(secondPlaceText, namesInOrder, 1);
        SetText(thirdPlaceText, namesInOrder, 2);

        if (winScreenPanel != null)
            winScreenPanel.SetActive(true);
    }

    private void SetText(TMP_Text field, List<string> names, int index)
    {
        if (field == null) return;
        field.text = index < names.Count ? names[index] : "-";
    }
}