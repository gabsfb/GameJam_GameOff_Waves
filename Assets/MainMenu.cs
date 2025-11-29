using UnityEngine;
using UnityEngine.SceneManagement;
public class MainMenu : MonoBehaviour
{
    public void BTN_StartGame()
    {
        SceneManager.LoadScene(1);
    }

    public void BTN_MainMenu()
    {
        SceneManager.LoadScene(0);
    }
}
