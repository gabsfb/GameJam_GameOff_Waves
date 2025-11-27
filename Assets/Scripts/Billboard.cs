using UnityEngine;

public class Billboard : MonoBehaviour
{
    private Camera mainCamera;
    
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        mainCamera = Camera.main;
        
        if (mainCamera == null)
        {
            Debug.LogWarning("Billboard: No se encontró una cámara principal con tag 'MainCamera'");
        }
    }

    // Update is called once per frame
    void Update()
    {
        if (mainCamera != null)
        {
            // Obtiene la rotación de la cámara y la invierte para que mire hacia ella
            Vector3 cameraRotation = mainCamera.transform.eulerAngles;
            transform.rotation = Quaternion.Euler(cameraRotation.x, cameraRotation.y, cameraRotation.z);
        }
    }
}
