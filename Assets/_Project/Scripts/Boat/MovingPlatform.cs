using UnityEngine;

// JOB: remember how this object moved this frame, so things standing on it can move along.
// PlatformRider (on the player) asks it "how far did the point under my feet move?".
[DefaultExecutionOrder(-150)] // after the boat moved, before the player
public class MovingPlatform : MonoBehaviour
{
    Vector3 previousPosition;
    Quaternion previousRotation;
    Vector3 lastPosition;
    Quaternion lastRotation;

    // How many degrees the platform turned this frame.
    public float YawDelta { get; private set; }

    void Awake()
    {
        lastPosition = previousPosition = transform.position;
        lastRotation = previousRotation = transform.rotation;
    }

    void Update()
    {
        previousPosition = lastPosition;
        previousRotation = lastRotation;
        lastPosition = transform.position;
        lastRotation = transform.rotation;

        YawDelta = Mathf.DeltaAngle(previousRotation.eulerAngles.y, lastRotation.eulerAngles.y);

        // The boat was moved by setting its transform. This tells the physics system
        // where the deck colliders are NOW, before the player walks on them.
        Physics.SyncTransforms();
    }

    // Where would a point that was riding on the platform end up after this frame's movement?
    public Vector3 GetPointDisplacement(Vector3 worldPoint)
    {
        Vector3 localOffset = Quaternion.Inverse(previousRotation) * (worldPoint - previousPosition);
        Vector3 newPoint = lastPosition + lastRotation * localOffset;
        return newPoint - worldPoint;
    }
}
