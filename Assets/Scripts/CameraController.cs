using UnityEngine;
using UnityEngine.InputSystem;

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

    SiegeBoard board;

    public void Configure(SiegeBoard map)
    {
        board = map;
        var focus = map.World(map.cameraStart);
        focus.y = (map.Get(Vector2Int.RoundToInt(map.cameraStart))?.height ?? 0)*map.rise;
        transform.position = focus;
        targetRotation = new Vector3(0,map.yaw,0);
        transform.eulerAngles = targetRotation;
        var camera = GetComponentInChildren<Camera>();
        camera.transform.localPosition = new Vector3(-13,23,-13)*map.zoom;
        if (camera.orthographic) camera.orthographicSize = 14*map.zoom;
    }

    void Start()
    {
        var map = FindFirstObjectByType<SiegeBoard>();
        if (map) Configure(map);
    }

    void LateUpdate()
    {
        if(!board) return;
        Rect bounds=board.limitToGrid ? new Rect(0,0,board.columns-1,board.rows-1) : board.cameraLimits;
        var p=transform.position;
        p.x=Mathf.Clamp(p.x,bounds.xMin*board.cellSize,bounds.xMax*board.cellSize);
        p.z=Mathf.Clamp(p.z,bounds.yMin*board.cellSize,bounds.yMax*board.cellSize);
        transform.position=p;
    }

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

    }

    void OnDisable()
    {
        cameraActions.Camera.Move.performed -= OnMovePerformed;
        cameraActions.Camera.Move.canceled -= OnMoveCanceled;
        cameraActions.Camera.RotateLeft.performed -= OnRotateLeft;
        cameraActions.Camera.RotateRight.performed -= OnRotateRight;

        cameraActions.Disable();

    }

    void Update()
    {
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
