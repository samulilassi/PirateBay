using UnityEngine;

// An "interface" is a promise: any script that says ": IInteractable" MUST have these methods.
// PlayerInteractor doesn't care WHAT it found (wheel, chest, door), only that it can be interacted with.
public interface IInteractable
{
    // Text shown on screen, e.g. "Press E to take the wheel".
    string GetPrompt(GameObject interactor);

    // Can this player use it right now? (e.g. false if someone else is already steering)
    bool CanInteract(GameObject interactor);

    // Do the thing.
    void Interact(GameObject interactor);
}
