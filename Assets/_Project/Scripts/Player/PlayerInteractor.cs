using UnityEngine;

// JOB: find the interactable the player is LOOKING at (first person), and use it when Interact is pressed.
// It uses the look angles from PlayerCommands, not the camera, so the server can do the same check later.
//
// Aiming is forgiving: instead of a thin laser we cast a thin TUBE (a "sphere cast"), so pointing the
// crosshair near any part of an item counts. We then check nothing solid is in the way.
public class PlayerInteractor : MonoBehaviour
{
    [SerializeField] InteractionSettings settings;

    [Tooltip("The player's eye point. The look ray starts here.")]
    [SerializeField] Transform head;

    // Extra distance allowed when checking for walls, so the item's own edge doesn't count as "in the way".
    const float LineOfSightTolerance = 0.05f;

    IPlayerCommandSource commandSource;
    PlayerHelm helm;
    readonly RaycastHit[] hits = new RaycastHit[16];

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
        Vector3 origin = head.position;
        Vector3 direction = Quaternion.Euler(cmd.LookPitch, cmd.LookYaw, 0f) * Vector3.forward;

        int count = Physics.SphereCastNonAlloc(origin, settings.aimAssistRadius, direction, hits,
                                               settings.interactRange, ~0, QueryTriggerInteraction.Collide);

        IInteractable best = null;
        float bestScore = float.MaxValue;

        for (int i = 0; i < count; i++)
        {
            Collider other = hits[i].collider;
            if (other.transform.IsChildOf(transform)) // our own body
                continue;

            IInteractable candidate = other.GetComponentInParent<IInteractable>();
            if (candidate == null || !candidate.CanInteract(gameObject))
                continue;

            // Prefer whatever is closest to the CENTRE of the crosshair, not just closest to us.
            Vector3 itemPoint = other.bounds.center;
            Vector3 toItem = itemPoint - origin;
            float offCentre = Vector3.Cross(direction, toItem).magnitude; // distance from the aim line
            if (offCentre >= bestScore || !HasLineOfSight(origin, other))
                continue;

            best = candidate;
            bestScore = offCentre;
        }
        return best;
    }

    // Is there a wall/crate between our eyes and the item?
    bool HasLineOfSight(Vector3 origin, Collider item)
    {
        Vector3 target = item.ClosestPoint(origin);
        Vector3 toTarget = target - origin;
        float distance = toTarget.magnitude;
        if (distance < LineOfSightTolerance)
            return true;

        // Ignore triggers (they're never solid) and look only for solid things in between.
        if (!Physics.Raycast(origin, toTarget / distance, out RaycastHit block, distance - LineOfSightTolerance,
                             ~0, QueryTriggerInteraction.Ignore))
            return true;

        // Hitting the item itself (or another part of the same item) is fine; anything else blocks the view.
        return block.collider == item ||
               block.collider.GetComponentInParent<IInteractable>() == item.GetComponentInParent<IInteractable>();
    }
}
