using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenu : MonoBehaviour
{
    public void playGame()
    {
        // Keep the menu music playing through the Wwise state transition.
        foreach (var emitter in FindObjectsByType<AkEvent>(FindObjectsSortMode.None))
        {
            if (emitter.data.Name == "Music_Play")
                GameManager.MusicPlayingId = emitter.playingId;
        }
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex +1);
    }

    public void Exit()
    {
        Application.Quit();
    }
        
}
