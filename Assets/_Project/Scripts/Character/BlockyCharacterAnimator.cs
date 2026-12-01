using UnityEngine;

// JOB: animate the blocky pirate body. Swings arms and legs when walking, bends the knees
// when crouching (feet stay on the ground), and tucks the legs when jumping.
// Purely VISUAL: it never changes where the player is or what they collide with.
//
// Every limb hangs from a "joint" (an empty object at the shoulder, elbow, hip or knee),
// and we only ever rotate joints around their X axis (the axis pointing to the side):
//   negative X = limb swings FORWARD, positive X = limb swings BACKWARD.
public class BlockyCharacterAnimator : MonoBehaviour
{
    [Header("Joints (filled in by the scene builder)")]
    [SerializeField] Transform hips;
    [SerializeField] Transform torso;
    [SerializeField] Transform leftHip, rightHip, leftKnee, rightKnee;
    [SerializeField] Transform leftShoulder, rightShoulder, leftElbow, rightElbow;

    [Header("Body measurements (metres)")]
    [SerializeField] float thighLength = 0.42f;
    [SerializeField] float shinLength = 0.42f;

    [Header("Walking")]
    [Tooltip("Metres covered by one step. Longer = slower leg swing for the same speed.")]
    [SerializeField] float strideLength = 0.8f;
    [Tooltip("How far the legs swing at full running speed (degrees).")]
    [SerializeField] float maxLegSwing = 35f;
    [Tooltip("How far the arms swing at full running speed (degrees).")]
    [SerializeField] float maxArmSwing = 40f;
    [Tooltip("Extra knee bend on the leg that's swinging forward (degrees).")]
    [SerializeField] float kneeLift = 40f;
    [Tooltip("Elbow bend when standing still / running (degrees).")]
    [SerializeField] float elbowRestBend = 12f;
    [SerializeField] float elbowRunBend = 60f;

    [Header("Crouching")]
    [Tooltip("How far the hips drop when fully crouched (metres).")]
    [SerializeField] float crouchHipDrop = 0.45f;
    [Tooltip("How far the upper body leans forward when fully crouched (degrees).")]
    [SerializeField] float crouchTorsoLean = 10f;

    [Header("Jumping")]
    [SerializeField] float airLegTuck = 25f;
    [SerializeField] float airArmRaise = 30f;

    [Header("Drinking")]
    // Upper arm straight forward (-80), forearm folded back up (130): the hand ends at the mouth.
    [Tooltip("Right upper arm angle while drinking (degrees, negative = forward/up).")]
    [SerializeField] float drinkArmRaise = -80f;
    [Tooltip("Right elbow bend while drinking (degrees).")]
    [SerializeField] float drinkElbowBend = 130f;
    [Tooltip("Fractions of the drink spent raising and lowering the arm (it holds in between).")]
    [SerializeField] float drinkRaiseTime = 0.25f;
    [SerializeField] float drinkLowerTime = 0.2f;

    [Tooltip("How quickly the body blends into the jump pose (higher = snappier).")]
    [SerializeField] float blendSpeed = 10f;

    // A leg can't be stretched to exactly its full length, or the maths below breaks.
    const float LegStretchMargin = 0.001f;
    const float MinimumHipHeight = 0.05f;

    PlayerMotor motor;
    PlayerCrouch crouch;
    PlayerDrinking drinking; // optional
    Vector3 hipsRestPosition;
    float walkPhase; // where we are in the walk cycle (radians)
    float airBlend;  // 0 = on the ground, 1 = in the air

    void Awake()
    {
        motor = GetComponent<PlayerMotor>();
        crouch = GetComponent<PlayerCrouch>();
        drinking = GetComponent<PlayerDrinking>();
        hipsRestPosition = hips.localPosition;
    }

    // LateUpdate runs after all movement this frame, so the pose matches where the body ended up.
    void LateUpdate()
    {
        float dt = Time.deltaTime;

        // While steering, the motor is switched off: stand still on the deck.
        bool motorActive = motor != null && motor.enabled;
        float speed = motorActive ? motor.WalkSpeed : 0f;
        float speedAmount = motorActive ? Mathf.Clamp01(speed / motor.RunSpeed) : 0f;
        bool grounded = !motorActive || motor.IsGrounded;
        float stand = crouch != null ? crouch.StandAmount : 1f;

        // ---- Walk cycle: one leg swing per step ----
        walkPhase += speed / strideLength * Mathf.PI * dt;
        float swing = Mathf.Sin(walkPhase); // -1..1

        float airTarget = grounded ? 0f : 1f;
        airBlend = Mathf.Lerp(airBlend, airTarget, 1f - Mathf.Exp(-blendSpeed * dt));
        float groundAmount = 1f - airBlend;

        // ---- Crouch: drop the hips, and bend the legs so the feet stay on the ground ----
        float hipDrop = (1f - stand) * crouchHipDrop;
        hips.localPosition = hipsRestPosition + Vector3.down * hipDrop;
        SolveLeg(thighLength + shinLength - hipDrop, out float crouchThigh, out float crouchKnee);

        torso.localRotation = Quaternion.Euler((1f - stand) * crouchTorsoLean, 0f, 0f); // torso points UP, so + leans forward

        // ---- Legs ----
        float legSwing = swing * maxLegSwing * speedAmount * groundAmount;
        PoseLeg(leftHip, leftKnee, crouchThigh, crouchKnee, legSwing, swing * speedAmount);
        PoseLeg(rightHip, rightKnee, crouchThigh, crouchKnee, -legSwing, -swing * speedAmount);

        // ---- Arms: each arm swings with the OPPOSITE leg, like a real walk ----
        float armSwing = swing * maxArmSwing * speedAmount * groundAmount;
        float armRaise = airArmRaise * airBlend;
        float elbowBend = elbowRestBend + elbowRunBend * speedAmount;
        leftShoulder.localRotation = Quaternion.Euler(armSwing - armRaise, 0f, 0f);
        rightShoulder.localRotation = Quaternion.Euler(-armSwing - armRaise, 0f, 0f);
        leftElbow.localRotation = Quaternion.Euler(-elbowBend, 0f, 0f);
        rightElbow.localRotation = Quaternion.Euler(-elbowBend, 0f, 0f);

        // ---- Drinking: lift the right hand to the mouth (blends in and out smoothly) ----
        float drink = 0f;
        if (drinking != null && drinking.IsDrinking)
        {
            float p = drinking.Progress;
            drink = Mathf.SmoothStep(0f, 1f, Mathf.Min(p / drinkRaiseTime, (1f - p) / drinkLowerTime));
        }
        if (drink > 0f)
        {
            float shoulder = Mathf.Lerp(-armSwing - armRaise, drinkArmRaise, drink);
            rightShoulder.localRotation = Quaternion.Euler(shoulder, 0f, 0f);
            rightElbow.localRotation = Quaternion.Euler(-Mathf.Lerp(elbowBend, drinkElbowBend, drink), 0f, 0f);
        }
    }

    // swingForward: degrees this leg swings forward right now. stepAmount: >0 while this leg moves forward.
    void PoseLeg(Transform hip, Transform knee, float crouchThigh, float crouchKnee, float swingForward, float stepAmount)
    {
        float tuck = airLegTuck * airBlend;

        // Thigh: forward = negative X.
        hip.localRotation = Quaternion.Euler(-(crouchThigh + swingForward + tuck), 0f, 0f);

        // Knee: the shin folds BACKWARD = positive X. Lift the knee on the forward-swinging leg.
        float lift = kneeLift * Mathf.Max(0f, stepAmount);
        knee.localRotation = Quaternion.Euler(crouchKnee + lift + tuck * 2f, 0f, 0f);
    }

    // "Inverse kinematics" for a two-part leg: given how high the hip is above the foot,
    // find the thigh angle and knee bend that put the foot straight below the hip.
    // Uses the law of cosines from triangle maths.
    void SolveLeg(float hipHeight, out float thighAngle, out float kneeBend)
    {
        float maxReach = thighLength + shinLength - LegStretchMargin;
        float d = Mathf.Clamp(hipHeight, MinimumHipHeight, maxReach);

        float cosHip = (thighLength * thighLength + d * d - shinLength * shinLength) / (2f * thighLength * d);
        thighAngle = Mathf.Acos(Mathf.Clamp(cosHip, -1f, 1f)) * Mathf.Rad2Deg;

        float cosKnee = (thighLength * thighLength + shinLength * shinLength - d * d) / (2f * thighLength * shinLength);
        float kneeInside = Mathf.Acos(Mathf.Clamp(cosKnee, -1f, 1f)) * Mathf.Rad2Deg;
        kneeBend = 180f - kneeInside;
    }
}
