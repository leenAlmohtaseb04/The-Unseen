using UnityEngine;

/// <summary>
/// PlayerInteraction
///
/// PURPOSE:
/// Single centralized system that detects what the player is looking at
/// via a raycast from the camera's center, and forwards hover/interact
/// events to whatever IInteractable object is being looked at.
///
/// WHAT IT MUST NOT DO:
/// Does not contain exhibit logic, video logic, or UI logic itself.
/// It only detects and forwards — the object itself (VideoController,
/// ExhibitInteraction, etc.) decides what happens.
///
/// ATTACHED TO:
/// The Main Camera (child of Player), or the Player root — either works
/// as long as 'rayOrigin' points to the camera transform.
///
/// REQUIRED COMPONENTS:
/// - None strictly required, but needs a reference to the camera transform.
/// </summary>
public class PlayerInteraction : MonoBehaviour
{
    [Header("Raycast Settings")]
    [SerializeField] private Transform rayOrigin;       // Usually the Main Camera
    [SerializeField] private float interactionDistance = 4f;
    [SerializeField] private LayerMask interactableLayers = ~0; // Default: everything

    [Header("Input")]
    [SerializeField] private KeyCode interactKey = KeyCode.E;
    [SerializeField] private bool alsoUseMouseLeftClick = true;

    private IInteractable currentTarget;

    private void Update()
    {
        DetectTarget();
        HandleInteractInput();
    }

    private void DetectTarget()
    {
        IInteractable hitInteractable = null;

        Ray ray = new Ray(rayOrigin.position, rayOrigin.forward);
        if (Physics.Raycast(ray, out RaycastHit hit, interactionDistance, interactableLayers))
        {
            hitInteractable = hit.collider.GetComponent<IInteractable>();
        }

        // Nothing changed — still looking at the same thing (or same nothing)
        if (hitInteractable == currentTarget)
            return;

        // Looking away from the previous target
        currentTarget?.OnHoverExit();

        // Looking at a new target
        currentTarget = hitInteractable;
        currentTarget?.OnHoverEnter();
    }

    private void HandleInteractInput()
    {
        if (currentTarget == null)
            return;

        bool pressed = Input.GetKeyDown(interactKey) ||
                       (alsoUseMouseLeftClick && Input.GetMouseButtonDown(0));

        if (pressed)
        {
            currentTarget.OnInteractPressed();
        }
    }
}