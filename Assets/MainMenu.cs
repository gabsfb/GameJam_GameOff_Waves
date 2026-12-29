using UnityEngine;
using UnityEngine.SceneManagement;
public class MainMenu : MonoBehaviour
{
    public void BTN_StartGame()
    {
        SiegeCampaign.Shared.PlayNext();
    }

    public void BTN_MainMenu()
    {
        SceneManager.LoadScene(0);
    }
}
