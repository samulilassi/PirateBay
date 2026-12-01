using UnityEngine;

// JOB: the first-person drinking animation: a bottle rises into view, tips up to your mouth, and goes away.
// This object hangs under the Main Camera, so it moves with your view. Purely visual.
// (Games call things held in front of the first-person camera a "view model".)
public class DrinkViewModel : MonoBehaviour
{
    [SerializeField] PlayerDrinking drinking;

    [Tooltip("The bottle model shown while drinking.")]
    [SerializeField] GameObject bottle;

    [Header("Positions in front of the camera (metres: right, up, forward)")]
    [SerializeField] Vector3 lowPosition = new Vector3(0.22f, -0.45f, 0.45f);   // bottom right, out of view
    [SerializeField] Vector3 mouthPosition = new Vector3(0.03f, -0.12f, 0.24f); // just under your nose

    [Header("Tilt (degrees, negative = tip the neck towards you)")]
    [SerializeField] float raisedTilt = -60f;
    [SerializeField] float emptyTilt = -100f;

    [Header("Timing (fractions of the whole drink)")]
    [SerializeField] float raiseEnd = 0.25f; // 0 .. raiseEnd: lift to the mouth
    [SerializeField] float lowerStart = 0.8f; // lowerStart .. 1: take it away

    void LateUpdate()
    {
        bool active = drinking != null && drinking.IsDrinking;
        if (bottle.activeSelf != active)
            bottle.SetActive(active);
        if (!active)
            return;

        float p = drinking.Progress;
        Vector3 position;
        float tilt;

        if (p < raiseEnd)                  // lifting
        {
            float t = Mathf.SmoothStep(0f, 1f, p / raiseEnd);
            position = Vector3.Lerp(lowPosition, mouthPosition, t);
            tilt = Mathf.Lerp(0f, raisedTilt, t);
        }
        else if (p < lowerStart)           // glug glug: tip further as it empties
        {
            float t = (p - raiseEnd) / (lowerStart - raiseEnd);
            position = mouthPosition;
            tilt = Mathf.Lerp(raisedTilt, emptyTilt, t);
        }
        else                               // lowering
        {
            float t = Mathf.SmoothStep(0f, 1f, (p - lowerStart) / (1f - lowerStart));
            position = Vector3.Lerp(mouthPosition, lowPosition, t);
            tilt = Mathf.Lerp(emptyTilt, 0f, t);
        }

        transform.localPosition = position;
        transform.localRotation = Quaternion.Euler(tilt, 0f, 0f);
    }
}
