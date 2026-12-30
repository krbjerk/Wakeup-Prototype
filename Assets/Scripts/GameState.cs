using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class SceneResetter : MonoBehaviour
{
    void Update()
    {
        if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
        {
            Time.timeScale = 1f; // In case the game was paused or in slow motion
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }
}