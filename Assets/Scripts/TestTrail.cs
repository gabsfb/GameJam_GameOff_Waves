using UnityEngine;

[ExecuteInEditMode]
public class TestTrail : MonoBehaviour
{
    [SerializeField] private float range = 5f;
    [SerializeField] private float animSpeed = 2f;
    
    private float initialZ;
    private float targetZ;
    private bool movingForward = true;
    private bool isInitialized = false;
    
    void Start()
    {
        Initialize();
    }
    
    void Update()
    {
        if (!isInitialized)
        {
            Initialize();
        }
        
        AnimateMovement();
    }
    
    private void Initialize()
    {
        initialZ = transform.position.z;
        targetZ = initialZ + range;
        isInitialized = true;
    }
    
    private void AnimateMovement()
    {
        Vector3 currentPos = transform.position;
        
        if (movingForward)
        {
            // Mover hacia adelante (initialZ + range)
            currentPos.z = Mathf.MoveTowards(currentPos.z, targetZ, animSpeed * Time.deltaTime);
            
            if (Mathf.Approximately(currentPos.z, targetZ))
            {
                movingForward = false; // Cambiar dirección
            }
        }
        else
        {
            // Regresar a la posición inicial
            currentPos.z = Mathf.MoveTowards(currentPos.z, initialZ, animSpeed * Time.deltaTime);
            
            if (Mathf.Approximately(currentPos.z, initialZ))
            {
                movingForward = true; // Reiniciar el ciclo
            }
        }
        
        transform.position = currentPos;
    }
    
    void OnValidate()
    {
        // Reinicializar cuando se cambien los valores en el inspector
        if (isInitialized)
        {
            Initialize();
        }
    }
}
