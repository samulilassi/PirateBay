using UnityEngine;

// JOB: the interactable steering wheel. Press E near it to take control of the boat, E again to let go.
// Only one player can steer at a time.
public class SteeringWheel : MonoBehaviour, IInteractable
{
    [SerializeField] BoatMotor boat;

    [Tooltip("Where the steering player stands. Its blue arrow (forward) should point to the bow.")]
    [SerializeField] Transform helmPoint;

    PlayerHelm helmsman; // who is steering right now (null = nobody)

    public BoatMotor Boat => boat;
    public Transform HelmPoint => helmPoint;

    public string GetPrompt(GameObject interactor)
    {
        return helmsman == null ? "Press E to take the wheel" : "Press E to let go of the wheel";
    }

    public bool CanInteract(GameObject interactor)
    {
        // Free wheel: anyone. Taken wheel: only the person holding it (so they can let go).
        return helmsman == null || helmsman.gameObject == interactor;
    }

    public void Interact(GameObject interactor)
    {
        PlayerHelm helm = interactor.GetComponent<PlayerHelm>();
        if (helm == null)
            return;

        if (helmsman == null)
        {
            helmsman = helm;
            helm.TakeWheel(this);
        }
        else if (helmsman == helm)
        {
            helm.LeaveWheel(); // LeaveWheel calls Release below
        }
    }

    public void Release(PlayerHelm helm)
    {
        if (helmsman == helm)
            helmsman = null;
    }
}
