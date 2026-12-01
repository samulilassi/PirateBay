using UnityEngine;

// JOB: move the boat WITHOUT going through solid things (island, dock, other boats).
// BoatMotor decides how the boat WANTS to move; BoatHull makes it actually move and reports collisions.
//
// How it works, in three steps:
//   1. Turn the boat.
//   2. "Sweep" the hull box forward (an invisible box flying ahead) and stop just before anything it would hit.
//   3. If the boat is still overlapping something (e.g. it turned its tail into a rock), push it back out.
[RequireComponent(typeof(Rigidbody))]
public class BoatHull : MonoBehaviour
{
    [Tooltip("The main hull box. Its shape is used for all collision checks.")]
    [SerializeField] BoxCollider hullCollider;

    [Tooltip("Gap the boat keeps from things it bumps into (metres). Avoids getting stuck exactly touching.")]
    [SerializeField] float skinWidth = 0.02f;

    [Tooltip("How many times per frame we try to push the boat out of overlaps.")]
    [SerializeField] int maxPushOutSteps = 4;

    // Reused arrays so we don't create garbage every frame.
    readonly RaycastHit[] castHits = new RaycastHit[16];
    readonly Collider[] overlaps = new Collider[16];

    public struct MoveResult
    {
        public bool Hit;       // did we bump into something?
        public Vector3 Normal; // which way the thing we hit was facing (flat, no up/down)
    }

    public MoveResult Move(Vector3 displacement, float yawDegrees)
    {
        var result = new MoveResult();

        // 1. Turn.
        transform.Rotate(0f, yawDegrees, 0f, Space.World);

        // 2. Slide, stopping before anything solid.
        displacement.y = 0f;
        float distance = displacement.magnitude;
        if (distance > 0f)
        {
            Vector3 direction = displacement / distance;
            if (SweepFirstHit(direction, distance + skinWidth, out RaycastHit hit))
            {
                distance = Mathf.Max(0f, hit.distance - skinWidth);
                result.Hit = true;
                result.Normal = Flat(hit.normal);
            }
            transform.position += direction * distance;
        }

        // Tell the physics system where the hull is now, before checking overlaps.
        Physics.SyncTransforms();

        // 3. Push out of anything we ended up inside.
        if (PushOutOfOverlaps(out Vector3 pushNormal))
        {
            result.Hit = true;
            result.Normal = pushNormal;
        }

        return result;
    }

    bool SweepFirstHit(Vector3 direction, float distance, out RaycastHit closest)
    {
        GetHullBox(out Vector3 centre, out Vector3 halfSize, out Quaternion rotation);
        int count = Physics.BoxCastNonAlloc(centre, halfSize, direction, castHits, rotation, distance,
                                            ~0, QueryTriggerInteraction.Ignore);
        closest = default;
        bool found = false;

        for (int i = 0; i < count; i++)
        {
            RaycastHit hit = castHits[i];
            // distance 0 = we were already touching it at the start; step 3 handles those.
            if (hit.distance <= 0f || ShouldIgnore(hit.collider))
                continue;

            if (!found || hit.distance < closest.distance)
            {
                closest = hit;
                found = true;
            }
        }
        return found;
    }

    bool PushOutOfOverlaps(out Vector3 normal)
    {
        normal = Vector3.zero;
        bool pushed = false;

        for (int step = 0; step < maxPushOutSteps; step++)
        {
            GetHullBox(out Vector3 centre, out Vector3 halfSize, out Quaternion rotation);
            int count = Physics.OverlapBoxNonAlloc(centre, halfSize, overlaps, rotation,
                                                   ~0, QueryTriggerInteraction.Ignore);
            bool pushedThisStep = false;

            for (int i = 0; i < count; i++)
            {
                Collider other = overlaps[i];
                if (ShouldIgnore(other))
                    continue;

                // ComputePenetration tells us which way, and how far, to move to stop overlapping.
                if (!Physics.ComputePenetration(hullCollider, hullCollider.transform.position, hullCollider.transform.rotation,
                                                other, other.transform.position, other.transform.rotation,
                                                out Vector3 direction, out float depth))
                    continue;

                Vector3 push = Flat(direction) * depth; // the boat only moves on the water, never up/down
                if (push.sqrMagnitude < skinWidth * skinWidth * 0.01f)
                    continue;

                transform.position += push + Flat(direction) * skinWidth;
                Physics.SyncTransforms();
                normal = Flat(direction);
                pushed = pushedThisStep = true;
            }

            if (!pushedThisStep)
                break;
        }
        return pushed;
    }

    // Our own colliders and players are never obstacles for the hull.
    bool ShouldIgnore(Collider other)
    {
        return other.transform.IsChildOf(transform) || other is CharacterController;
    }

    void GetHullBox(out Vector3 centre, out Vector3 halfSize, out Quaternion rotation)
    {
        Transform t = hullCollider.transform;
        centre = t.TransformPoint(hullCollider.center);
        halfSize = Vector3.Scale(hullCollider.size, t.lossyScale) * 0.5f;
        rotation = t.rotation;
    }

    static Vector3 Flat(Vector3 v)
    {
        v.y = 0f;
        return v.sqrMagnitude > 0f ? v.normalized : Vector3.zero;
    }
}
