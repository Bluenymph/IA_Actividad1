using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class FirstPersonController : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private Transform cameraPivot;

    [Header("Movimiento")]
    [SerializeField] private float walkSpeed = 5f;
    [SerializeField] private float sprintSpeed = 8f;
    [SerializeField] private float crouchSpeed = 2.5f;
    [SerializeField] private float jumpHeight = 1.2f;
    [SerializeField] private float gravity = -20f;

    [Header("Mirada")]
    [SerializeField] private float mouseSensitivity = 0.1f;
    [SerializeField] private float maxLookAngle = 85f;

    [Header("Agacharse")]
    [SerializeField] private float standHeight = 1.8f;
    [SerializeField] private float crouchHeight = 1.0f;
    [SerializeField] private float crouchTransitionSpeed = 10f;

    private CharacterController controller;
    private float verticalVelocity;
    private float pitch;
    private bool isCrouching;
    private float cameraStandY;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        if (cameraPivot == null && Camera.main != null) cameraPivot = Camera.main.transform;
        cameraStandY = cameraPivot.localPosition.y;
        controller.height = standHeight;
        controller.center = new Vector3(0f, standHeight / 2f, 0f);
        LockCursor(true);
    }

    private void Update()
    {
        Keyboard kb = Keyboard.current;
        Mouse mouse = Mouse.current;
        if (kb == null || mouse == null) return;

        if (kb.escapeKey.wasPressedThisFrame) LockCursor(false);
        if (mouse.leftButton.wasPressedThisFrame && Cursor.lockState != CursorLockMode.Locked) LockCursor(true);

        Look(mouse);
        HandleCrouch(kb);
        Move(kb);
    }

    private void Look(Mouse mouse)
    {
        if (Cursor.lockState != CursorLockMode.Locked) return;

        Vector2 delta = mouse.delta.ReadValue() * mouseSensitivity;

        transform.Rotate(Vector3.up * delta.x);
        pitch = Mathf.Clamp(pitch - delta.y, -maxLookAngle, maxLookAngle);
        cameraPivot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
    }

    private void HandleCrouch(Keyboard kb)
    {
        bool wantsCrouch = kb.leftCtrlKey.isPressed;
        
        if (!wantsCrouch && isCrouching && Physics.SphereCast(transform.position + Vector3.up * crouchHeight * 0.5f,
            controller.radius * 0.9f, Vector3.up, out _, standHeight - crouchHeight * 0.5f, ~0, QueryTriggerInteraction.Ignore))
            wantsCrouch = true;

        isCrouching = wantsCrouch;

        float targetHeight = isCrouching ? crouchHeight : standHeight;
        controller.height = Mathf.Lerp(controller.height, targetHeight, Time.deltaTime * crouchTransitionSpeed);
        controller.center = new Vector3(0f, controller.height / 2f, 0f);

        float camY = cameraStandY * (controller.height / standHeight);
        Vector3 p = cameraPivot.localPosition;
        cameraPivot.localPosition = new Vector3(p.x, camY, p.z);
    }

    private void Move(Keyboard kb)
    {
        float h = (kb.dKey.isPressed ? 1f : 0f) - (kb.aKey.isPressed ? 1f : 0f);
        float v = (kb.wKey.isPressed ? 1f : 0f) - (kb.sKey.isPressed ? 1f : 0f);

        float speed = isCrouching ? crouchSpeed : (kb.leftShiftKey.isPressed ? sprintSpeed : walkSpeed);
        Vector3 move = Vector3.ClampMagnitude(transform.right * h + transform.forward * v, 1f) * speed;

        if (controller.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;

        if (kb.spaceKey.wasPressedThisFrame && controller.isGrounded && !isCrouching)
            verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);

        verticalVelocity += gravity * Time.deltaTime;
        move.y = verticalVelocity;

        controller.Move(move * Time.deltaTime);
    }

    private static void LockCursor(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }
}
