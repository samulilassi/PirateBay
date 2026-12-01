using UnityEngine;

// JOB: find the interactable the player is LOOKING at (first person), and use it when Interact is pressed.
// It uses the look angles from PlayerCommands, not the camera, so the server can do the same check later.
public class PlayerInteractor : MonoBehaviour
{
    [SerializeField] InteractionSettings settings;

    [Tooltip("The player's eye point. The look ray starts here.")]
    [SerializeField] Transform head;

    IPlayerCommandSource commandSource;
    PlayerHelm helm;

    // What we would interact with right now (null = nothing). The prompt UI reads this.
    public IInteractable CurrentTarget { get; private set; }

    void Awake()
    {
        commandSource = GetComponent<IPlayerCommandSource>();
        helm = GetComponent<PlayerHelm>();
    }

    void Update()
    {
        PlayerCommands cmd = commandSource.Current;

        // While steering you can look around freely; E always lets go of the wheel.
        CurrentTarget = (helm != null && helm.IsSteering) ? helm.Wheel : FindLookedAtInteractable(cmd);

        if (CurrentTarget != null && cmd.InteractPressed)
            CurrentTarget.Interact(gameObject);
    }

    IInteractable FindLookedAtInteractable(PlayerCommands cmd)
    {
        Vector3 lookDirection = Quaternion.Euler(cmd.LookPitch, cmd.LookYaw, 0f) * Vector3.forward;

        // A raycast is an invisible laser: it returns the first collider it hits.
        // It starts inside our own CharacterController, and rays ignore colliders they start inside.
        if (!Physics.Raycast(head.position, lookDirection, out RaycastHit hit, settings.interactRange,
                             ~0, QueryTriggerInteraction.Collide))
            return null;

        IInteractable candidate = hit.collider.GetComponentInParent<IInteractable>();
        if (candidate == null || !candidate.CanInteract(gameObject))
            return null;

        return candidate;
    }
}
