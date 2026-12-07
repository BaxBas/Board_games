using UnityEngine;
using TMPro;

public class NameScript : MonoBehaviour
{
    TextMeshPro tMP;

    public string PlayerName { get; private set; } = "";

    void Awake()
    {
        tMP = transform.Find("NameField").gameObject.GetComponent<TextMeshPro>();
    }

    public void SetPlayerName(string name)
    {
        PlayerName = name;
        tMP.text = name;
        tMP.color = new Color32(
            (byte)Random.Range(0, 255),
            (byte)Random.Range(0, 255),
            (byte)Random.Range(0, 255),
            255);
    }
}