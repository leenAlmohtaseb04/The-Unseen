using UnityEngine;

/// <summary>
/// PlayerController
///
/// PURPOSE:
/// Handles ONLY player movement and mouse-look camera rotation.
/// Does NOT handle UI, audio, exhibit interaction, or localization.
/// Those systems should read player position/state from here if needed,
/// but this script should never call into them directly.
///
/// ATTACHED TO:
/// The Player root GameObject (must also have a CharacterController component).
///
/// REQUIRED COMPONENTS:
/// - CharacterController (on this GameObject)
/// - A child Camera (assigned via playerCamera)
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    [Header("Movement Settings")]
    [SerializeField] private float walkSpeed = 3.5f;
    [SerializeField] private float gravity = -9.81f;

    [Header("Mouse Look Settings")]
    [SerializeField] private Transform playerCamera;
    [SerializeField] private float mouseSensitivity = 2f;
    [SerializeField] private float minLookAngle = -80f;
    [SerializeField] private float maxLookAngle = 80f;

    [Header("Cursor Lock")]
    [SerializeField] private bool lockCursorOnStart = true;

    private CharacterController controller;
    private Vector3 velocity;
    private float verticalLookRotation = 0f;

    // Stores the position/rotation the player should return to
    // when "Return to Start" is selected from the menu.
    private Vector3 startPosition;
    private Quaternion startRotation;

    // Set to false to temporarily disable movement/look
    // (e.g. while the menu is open). Controlled from outside,
    // but PlayerController does not decide WHEN to disable itself.
    public bool InputEnabled { get; set; } = true;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();

        startPosition = transform.position;
        startRotation = transform.rotation;
    }

    private void Start()
    {
        if (lockCursorOnStart)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    private void Update()
    {
        if (!InputEnabled)
            return;

        HandleMouseLook();
        HandleMovement();
    }

    private void HandleMouseLook()
    {
        float mouseX = Input.GetAxis("Mouse X") * mouseSensitivity;
        float mouseY = Input.GetAxis("Mouse Y") * mouseSensitivity;

        // Rotate the whole player body left/right
        transform.Rotate(Vector3.up * mouseX);

        // Rotate only the camera up/down, clamped
        verticalLookRotation -= mouseY;
        verticalLookRotation = Mathf.Clamp(verticalLookRotation, minLookAngle, maxLookAngle);

        if (playerCamera != null)
        {
            playerCamera.localRotation = Quaternion.Euler(verticalLookRotation, 0f, 0f);
        }
    }

    private void HandleMovement()
    {
        float horizontal = Input.GetAxis("Horizontal");
        float vertical = Input.GetAxis("Vertical");

        Vector3 move = (transform.right * horizontal) + (transform.forward * vertical);
        move = Vector3.ClampMagnitude(move, 1f) * walkSpeed;

        // إذا كان اللاعب ملامساً للأرض أو الدرج، نطبق قوة سفلية كافية لتثبيته ومنع القفز عند النزول
        if (controller.isGrounded)
        {
            velocity.y = -6f; // كانت -2f، زيادتها تمنع الطفو وتجعل نزول الدرج ناعماً وملاصقاً
        }
        else
        {
            velocity.y += gravity * Time.deltaTime;
        }

        Vector3 finalMove = (move * Time.deltaTime) + (velocity * Time.deltaTime);
        controller.Move(finalMove);
    }

    /// <summary>
    /// Called by PlayerSpawnManager when "Return to Start" is selected.
    /// PlayerController does not decide when this happens, it only
    /// exposes the ability to teleport back and reset look rotation.
    /// </summary>
    public void ReturnToStart()
    {
        controller.enabled = false; // avoid CharacterController fighting the teleport
        transform.position = startPosition;
        transform.rotation = startRotation;
        verticalLookRotation = 0f;

        if (playerCamera != null)
        {
            playerCamera.localRotation = Quaternion.identity;
        }

        velocity = Vector3.zero;
        controller.enabled = true;
    }

    /// <summary>
    /// Allows PlayerSpawnManager to overwrite what "start" means,
    /// e.g. after the intro sequence finishes at the statue.
    /// </summary>
    public void SetStartPoint(Vector3 position, Quaternion rotation)
    {
        startPosition = position;
        startRotation = rotation;
    }
}