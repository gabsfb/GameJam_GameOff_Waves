using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;

public class CameraController : MonoBehaviour
{
    [SerializeField] private Camera_Actions cameraActions;
    [SerializeField] private float initialMoveSpeed = 5f;
    [SerializeField] private float maxMoveSpeed = 15f;
    [SerializeField] private float rotationSpeed = 5f;
    [SerializeField] private float speedTransitionRate = 5f;

    
    private Vector2 moveInput;
    private Vector3 targetRotation;
    private float targetSpeed;
    private float currentSpeed;
    private Rigidbody rb;

    private bool isManualInput = true;
    private Coroutine cameraLerpCoroutine;
    
    void Awake()
    {

        cameraActions = new Camera_Actions();
        
        rb = GetComponent<Rigidbody>();
        
        targetRotation = transform.eulerAngles;
        
        currentSpeed = initialMoveSpeed;
        targetSpeed = initialMoveSpeed;
    }
    
    void OnEnable()
    {
        cameraActions.Enable();
        
        cameraActions.Camera.Move.performed += OnMovePerformed;
        cameraActions.Camera.Move.canceled += OnMoveCanceled;
        cameraActions.Camera.RotateLeft.performed += OnRotateLeft;
        cameraActions.Camera.RotateRight.performed += OnRotateRight;


        CanvasManager.OnEndOfTurn += () => { 
            isManualInput = false; 
            rb.linearVelocity = Vector3.zero;
            };
        CanvasManager.OnPrepareTurn += () => { 
            isManualInput = true; 

            };
    }
    
    void OnDisable()
    {
        cameraActions.Camera.Move.performed -= OnMovePerformed;
        cameraActions.Camera.Move.canceled -= OnMoveCanceled;
        cameraActions.Camera.RotateLeft.performed -= OnRotateLeft;
        cameraActions.Camera.RotateRight.performed -= OnRotateRight;
        
        cameraActions.Disable();

        CanvasManager.OnEndOfTurn -= () => { isManualInput = false; };
        CanvasManager.OnPrepareTurn -= () => { isManualInput = true; };
    }
    
    void Update()
    {
        if(isManualInput)
            HandlePositionByInput();
        
    }


    private void HandlePositionByInput()
    {
        if (moveInput != Vector2.zero)
        {
            targetSpeed = maxMoveSpeed;
        }
        else
        {
            targetSpeed = initialMoveSpeed;
        }
        

        currentSpeed = Mathf.Lerp(currentSpeed, targetSpeed, speedTransitionRate * Time.deltaTime);
        

        if (rb != null)
        {
            Vector3 movement = Vector3.zero;
            
            if (moveInput != Vector2.zero)
            {
                movement = new Vector3(moveInput.x, 0, moveInput.y);
                

                float currentYRotation = transform.eulerAngles.y + 45f;
                movement = Quaternion.AngleAxis(currentYRotation, Vector3.up) * movement;
                movement = movement.normalized * currentSpeed;
            }
            

            rb.linearVelocity = new Vector3(movement.x, rb.linearVelocity.y, movement.z);
        }
        

        Vector3 currentRotation = transform.eulerAngles;
        Vector3 smoothedRotation = new Vector3(
            Mathf.LerpAngle(currentRotation.x, targetRotation.x, rotationSpeed * Time.deltaTime),
            Mathf.LerpAngle(currentRotation.y, targetRotation.y, rotationSpeed * Time.deltaTime),
            Mathf.LerpAngle(currentRotation.z, targetRotation.z, rotationSpeed * Time.deltaTime)
        );
        transform.eulerAngles = smoothedRotation;
    }
    
    public void HandlePositionByExternal(Vector3 worldPosition)
    {
        // Detener cualquier lerp anterior
        if (cameraLerpCoroutine != null)
        {
            StopCoroutine(cameraLerpCoroutine);
        }

        // Iniciar nuevo lerp de cámara
        cameraLerpCoroutine = StartCoroutine(LerpCameraToPosition(worldPosition));
    }

    private IEnumerator LerpCameraToPosition(Vector3 targetWorldPosition)
    {
        // Obtener posición inicial de la cámara
        Vector3 startPosition = transform.position;
        
        // Crear posición objetivo manteniendo Y de la cámara, solo cambiar X y Z
        Vector3 targetPosition = new Vector3(targetWorldPosition.x, startPosition.y, targetWorldPosition.z);
        
        float elapsedTime = 0f;
        float lerpDuration = 0.5f;

        while (elapsedTime < lerpDuration)
        {
            elapsedTime += Time.deltaTime;
            float t = elapsedTime / lerpDuration;
            
            // Lerp suave usando smoothstep para mejor transición
            t = t * t * (3f - 2f * t);
            
            Vector3 lerpedPosition = Vector3.Lerp(startPosition, targetPosition, t);
            transform.position = lerpedPosition;
            
            yield return null;
        }

        // Asegurar que termine exactamente en la posición objetivo
        transform.position = targetPosition;
        cameraLerpCoroutine = null;
    }

    private void OnMovePerformed(InputAction.CallbackContext context)
    {
        moveInput = context.ReadValue<Vector2>();
    }
    
    private void OnMoveCanceled(InputAction.CallbackContext context)
    {
        moveInput = Vector2.zero;
    }
    
    private void OnRotateLeft(InputAction.CallbackContext context)
    {
        targetRotation.y = (targetRotation.y + 45f) % 360f;
    }
    
    private void OnRotateRight(InputAction.CallbackContext context)
    {
        targetRotation.y = (targetRotation.y - 45f + 360f) % 360f;
    }
}
