using UnityEngine;

// JOB: while this player holds the steering wheel, keep them at the helm
// and turn their movement keys into helm orders:
//   tap W = more sail, tap S = less sail, hold A/D = rudder left/right.
[DefaultExecutionOrder(-120)] // after the boat has moved this frame, before the player scripts
public class PlayerHelm : MonoBehaviour
{
    // How far the stick/key must be pushed to count as a "tap" for the sails.
    const float SailTapThreshold = 0.5f;

    SteeringWheel wheel;
    IPlayerCommandSource commandSource;
    CharacterController controller;
    PlayerMotor motor;
    float previousForwardInput;

    public bool IsSteering => wheel != null;
    public SteeringWheel Wheel => wheel;

    void Awake()
    {
        commandSource = GetComponent<IPlayerCommandSource>();
        controller = GetComponent<CharacterController>();
        motor = GetComponent<PlayerMotor>();
    }

    public void TakeWheel(SteeringWheel newWheel)
    {
        wheel = newWheel;
        previousForwardInput = 0f;
        // Switch off walking while steering.
        motor.enabled = false;
        controller.enabled = false; // lets us place the player exactly at the helm
    }

    public void LeaveWheel()
    {
        if (wheel == null)
            return;

        if (wheel.Boat != null)
            wheel.Boat.ReleaseHelm();
        wheel.Release(this);
        wheel = null;

        controller.enabled = true;
        motor.enabled = true;
    }

    void Update()
    {
        if (wheel == null)
            return;

        // Stand at the helm point (it moves with the boat).
        transform.SetPositionAndRotation(wheel.HelmPoint.position, wheel.HelmPoint.rotation);

        Vector2 move = commandSource.Current.MoveInput;

        // Sails change one step per tap, so you don't have to hold a key the whole voyage.
        if (move.y > SailTapThreshold && previousForwardInput <= SailTapThreshold)
            wheel.Boat.ChangeSail(+1);
        else if (move.y < -SailTapThreshold && previousForwardInput >= -SailTapThreshold)
            wheel.Boat.ChangeSail(-1);
        previousForwardInput = move.y;

        wheel.Boat.SetRudder(move.x);
    }

    void OnDisable()
    {
        LeaveWheel();
    }
}
