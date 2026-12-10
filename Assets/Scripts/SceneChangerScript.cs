using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;
using System;

public class SceneChangerScript : MonoBehaviour
{
    public SaveLoadScript saveLoadScript;
    public FadeScript fadeScript;

    public void CLoseGame()
    {
        StartCoroutine(Delay("quit", null, null, -1));
    }

    public IEnumerator Delay(string action, int[] charIndices, string[] playerNames, int playerCount, string sceneName = null)
    {
        if (string.Equals(action, "quit", StringComparison.OrdinalIgnoreCase))
        {
            yield return new WaitForSeconds(0.5f);
            PlayerPrefs.DeleteAll();

#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            yield return fadeScript.FadeOut(0.1f);
            Application.Quit();
#endif
        }
        else if (string.Equals(action, "play", StringComparison.OrdinalIgnoreCase))
        {
            yield return fadeScript.FadeOut(0.1f);
            saveLoadScript.SavePlayerData(charIndices, playerNames, playerCount);

            // Load the scene picked in the game mode dropdown (scene 1 if none was given)
            if (!string.IsNullOrEmpty(sceneName))
                SceneManager.LoadScene(sceneName, LoadSceneMode.Single);
            else
                SceneManager.LoadScene(1, LoadSceneMode.Single);
        }
        else if (string.Equals(action, "menu", StringComparison.OrdinalIgnoreCase))
        {
            yield return fadeScript.FadeOut(0.1f);
            SceneManager.LoadScene(0, LoadSceneMode.Single);
        }
    }

    public void ToMainMenu()
    {
        StartCoroutine(Delay("menu", null, null, -1));
    }
}