using UnityEngine;

// JOB: crouch while the Crouch button is held (C on keyboard).
// Shrinks the character's collision capsule, lowers the eyes (camera), and refuses to
// stand up if there's something solid above your head. The visible body bends its legs by
// itself (BlockyCharacterAnimator reads StandAmount).
[DefaultExecutionOrder(-50)] // before PlayerMotor, so the motor already knows if we're crouching
[RequireComponent(typeof(CharacterController))]
public class PlayerCrouch : MonoBehaviour
{
    [SerializeField] PlayerMovementSettings settings;

    [Tooltip("The eye point (camera). Moves down when crouching.")]
    [SerializeField] Transform head;

    // Slightly thinner test capsule, so touching a wall doesn't count as "blocked".
    const float HeadroomCheckRadiusScale = 0.9f;

    CharacterController controller;
    IPlayerCommandSource commandSource;
    float currentHeight;
    readonly Collider[] overlaps = new Collider[8];

    public bool IsCrouching { get; private set; }

    // 0 = fully crouched, 1 = fully standing (smoothly in between while changing).
    public float StandAmount { get; private set; } = 1f;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        commandSource = GetComponent<IPlayerCommandSource>();
        currentHeight = settings.characterHeight;
    }

    void Update()
    {
        if (!controller.enabled) // e.g. while steering
            return;

        bool wantsToCrouch = commandSource.Current.CrouchHeld;

        // Let go of crouch under a low ceiling? Stay down until there's room.
        if (!wantsToCrouch && IsCrouching && !HasHeadroomToStand())
            wantsToCrouch = true;

        IsCrouching = wantsToCrouch;

        float targetHeight = IsCrouching ? settings.crouchHeight : settings.characterHeight;
        currentHeight = Mathf.MoveTowards(currentHeight, targetHeight, settings.crouchTransitionSpeed * Time.deltaTime);
        ApplyHeight(currentHeight);
    }

    void ApplyHeight(float height)
    {
        // The pivot is at the feet, so the capsule's centre is always half its height up.
        controller.height = height;
        controller.center = new Vector3(0f, height / 2f, 0f);

        StandAmount = Mathf.InverseLerp(settings.crouchHeight, settings.characterHeight, height);
        float eyeY = Mathf.Lerp(settings.crouchEyeHeight, settings.eyeHeight, StandAmount);
        head.localPosition = new Vector3(0f, eyeY, settings.eyeForwardOffset);
    }

    // Is there empty space between the top of our crouched body and full standing height?
    bool HasHeadroomToStand()
    {
        float radius = settings.characterRadius * HeadroomCheckRadiusScale;
        Vector3 bottom = transform.position + Vector3.up * (currentHeight - settings.characterRadius);
        Vector3 top = transform.position + Vector3.up * (settings.characterHeight - settings.characterRadius);

        int count = Physics.OverlapCapsuleNonAlloc(bottom, top, radius, overlaps, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            if (overlaps[i] != controller) // our own capsule doesn't count
                return false;
        }
        return true;
    }
}
