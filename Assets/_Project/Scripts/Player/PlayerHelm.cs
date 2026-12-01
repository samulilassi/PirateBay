using UnityEngine;

// JOB: while this player holds the steering wheel, keep them at the helm
// and pass their movement input to the boat instead of to their legs.
[DefaultExecutionOrder(-120)] // after the boat has moved this frame, before the player scripts
public class PlayerHelm : MonoBehaviour
{
    SteeringWheel wheel;
    IPlayerCommandSource commandSource;
    CharacterController controller;
    PlayerMotor motor;
    PlatformRider rider;

    public bool IsSteering => wheel != null;
    public SteeringWheel Wheel => wheel;

    void Awake()
    {
        commandSource = GetComponent<IPlayerCommandSource>();
        controller = GetComponent<CharacterController>();
        motor = GetComponent<PlayerMotor>();
        rider = GetComponent<PlatformRider>();
    }

    public void TakeWheel(SteeringWheel newWheel)
    {
        wheel = newWheel;
        // Switch off walking while steering.
        motor.enabled = false;
        rider.enabled = false;
        controller.enabled = false; // lets us place the player exactly at the helm
    }

    public void LeaveWheel()
    {
        if (wheel == null)
            return;

        if (wheel.Boat != null)
            wheel.Boat.ClearHelmInput();
        wheel.Release(this);
        wheel = null;

        controller.enabled = true;
        rider.enabled = true;
        motor.enabled = true;
    }

    void Update()
    {
        if (wheel == null)
            return;

        // Stand at the helm point (it moves with the boat).
        transform.SetPositionAndRotation(wheel.HelmPoint.position, wheel.HelmPoint.rotation);

        // W/S = throttle, A/D = rudder.
        Vector2 move = commandSource.Current.MoveInput;
        wheel.Boat.SetHelmInput(move.y, move.x);
    }

    void OnDisable()
    {
        LeaveWheel();
    }
}
