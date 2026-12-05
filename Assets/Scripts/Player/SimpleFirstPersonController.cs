using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[RequireComponent(typeof(CharacterController))]
public class SimpleFirstPersonController : MonoBehaviour
{
    public Transform cameraTransform;
    public float moveSpeed = 4f;
    public float crouchSpeed = 2.2f;
    public float mouseSensitivity = 0.15f;

    [Header("Crouch Settings (Left Ctrl or C)")]
    public float standingHeight = 2f;
    public float crouchHeight = 1.1f;
    public float standingCameraY = 0.6f;
    public float crouchCameraY = 0.05f;
    public float crouchTransitionSpeed = 10f;

    private CharacterController controller;
    private float verticalLookRotation = 0f;
    private bool isCrouching = false;

    void Start()
    {
        controller = GetComponent<CharacterController>();
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void Update()
    {
        if (GameInputGate.IsGameplayBlocked) return;

        HandleCursorToggle();
        if (Cursor.lockState != CursorLockMode.Locked) return;

        HandleLook();
        HandleCrouch();
        HandleMove();
    }

    void HandleCursorToggle()
    {
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            bool locked = Cursor.lockState == CursorLockMode.Locked;
            Cursor.lockState = locked ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = locked;
        }
#else
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            bool locked = Cursor.lockState == CursorLockMode.Locked;
            Cursor.lockState = locked ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = locked;
        }
#endif
    }

    void HandleLook()
    {
        Vector2 lookDelta = Vector2.zero;

#if ENABLE_INPUT_SYSTEM
        if (Mouse.current != null)
            lookDelta = Mouse.current.delta.ReadValue() * mouseSensitivity;
#else
        lookDelta = new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y")) * (mouseSensitivity * 15f);
#endif

        transform.Rotate(Vector3.up * lookDelta.x);

        verticalLookRotation = Mathf.Clamp(verticalLookRotation - lookDelta.y, -80f, 80f);
        if (cameraTransform != null)
            cameraTransform.localRotation = Quaternion.Euler(verticalLookRotation, 0f, 0f);
    }

    void HandleCrouch()
    {
#if ENABLE_INPUT_SYSTEM
        isCrouching = Keyboard.current != null &&
                      (Keyboard.current.leftCtrlKey.isPressed || Keyboard.current.cKey.isPressed);
#else
        isCrouching = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.C);
#endif

        float targetHeight = isCrouching ? crouchHeight : standingHeight;
        controller.height = Mathf.Lerp(controller.height, targetHeight, Time.deltaTime * crouchTransitionSpeed);

        // Keep bottom of collider grounded while shrinking height
        float centerY = -(standingHeight - controller.height) * 0.5f;
        controller.center = new Vector3(0f, centerY, 0f);

        if (cameraTransform != null)
        {
            Vector3 camPos = cameraTransform.localPosition;
            float targetCamY = isCrouching ? crouchCameraY : standingCameraY;
            camPos.y = Mathf.Lerp(camPos.y, targetCamY, Time.deltaTime * crouchTransitionSpeed);
            cameraTransform.localPosition = camPos;
        }
    }

    void HandleMove()
    {
        float x = 0f;
        float z = 0f;

#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null)
        {
            if (Keyboard.current.aKey.isPressed) x -= 1f;
            if (Keyboard.current.dKey.isPressed) x += 1f;
            if (Keyboard.current.wKey.isPressed) z += 1f;
            if (Keyboard.current.sKey.isPressed) z -= 1f;
        }
#else
        x = Input.GetAxis("Horizontal");
        z = Input.GetAxis("Vertical");
#endif

        float speed = isCrouching ? crouchSpeed : moveSpeed;
        Vector3 move = (transform.right * x + transform.forward * z).normalized;
        controller.SimpleMove(move * speed);
    }
}