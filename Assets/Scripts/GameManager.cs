using UnityEngine;

public class GameManager : MonoBehaviour
{

    void OnEnable()
    {
        CanvasManager.OnStartGame += OnGameStart;
    }
    
    void OnDisable()
    {
        CanvasManager.OnStartGame -= OnGameStart;
    }
    
    private void OnGameStart()
    {
        Debug.Log("Game Manager initiating game start sequence");
    }


}
