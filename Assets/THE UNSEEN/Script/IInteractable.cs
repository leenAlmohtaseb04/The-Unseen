using UnityEngine;

/// <summary>
/// IInteractable
///
/// Any object in the gallery that PlayerInteraction can detect
/// (video screens, exhibits, etc.) implements this interface.
/// PlayerInteraction never needs to know the concrete type —
/// it only calls these methods.
/// </summary>
public interface IInteractable
{
    /// <summary>Called once, the frame the raycast starts hitting this object.</summary>
    void OnHoverEnter();

    /// <summary>Called once, the frame the raycast stops hitting this object.</summary>
    void OnHoverExit();

    /// <summary>
    /// Called when the player presses the interact button WHILE hovering this object.
    /// Exhibits that only need hover (no button press) can leave this empty.
    /// </summary>
    void OnInteractPressed();
}