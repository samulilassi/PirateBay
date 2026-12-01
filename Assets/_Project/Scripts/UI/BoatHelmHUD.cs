using UnityEngine;

// JOB: while steering, show the boat's speed, sail setting and rudder position on screen.
// Quick OnGUI debug UI for now, like the crosshair and the interaction prompt.
public class BoatHelmHUD : MonoBehaviour
{
    [SerializeField] PlayerHelm helm;

    const float KnotsPerMetrePerSecond = 1.944f; // sailors measure speed in knots
    const int RudderBarHalfWidth = 5;            // characters on each side of the centre mark

    [SerializeField] int fontSize = 20;
    [SerializeField] Vector2 position = new Vector2(20f, 20f);
    [SerializeField] Vector2 boxSize = new Vector2(320f, 140f);

    [Tooltip("How long the '-15 HP' hit message stays on screen (seconds).")]
    [SerializeField] float hitMessageTime = 1.5f;

    GUIStyle style;

    void OnGUI()
    {
        if (helm == null || !helm.IsSteering || helm.Wheel.Boat == null)
            return;

        if (style == null)
        {
            style = new GUIStyle(GUI.skin.box) { fontSize = fontSize, alignment = TextAnchor.UpperLeft };
            style.normal.textColor = Color.white;
        }

        BoatMotor boat = helm.Wheel.Boat;
        float knots = boat.ForwardSpeed * KnotsPerMetrePerSecond;

        string text =
            $"Speed: {knots:0.0} kn\n" +
            $"Sails: {SailName(boat.SailLevel, boat.Stats.maxSailLevel)}   (W / S)\n" +
            $"Rudder: {RudderBar(boat.Rudder)}   (A / D)\n" +
            HullLine(boat.GetComponent<BoatHealth>());

        GUI.Box(new Rect(position, boxSize), text, style);
    }

    string HullLine(BoatHealth health)
    {
        if (health == null)
            return "";
        if (health.IsWrecked)
            return "Hull: WRECKED";

        string line = $"Hull: {health.Health:0} / {health.MaxHealth:0}";
        if (Time.time - health.LastDamageTime < hitMessageTime)
            line += $"   CRASH! -{health.LastDamage:0}";
        return line;
    }

    static string SailName(int level, int max)
    {
        if (level < 0) return "Backed";
        if (level == 0) return "Down";
        if (level == max) return "Full";
        return $"{level}/{max}";
    }

    // Draws something like  -----|##---  to show where the rudder is.
    static string RudderBar(float rudder)
    {
        int offset = Mathf.RoundToInt(rudder * RudderBarHalfWidth);
        var chars = new char[RudderBarHalfWidth * 2 + 1];
        for (int i = 0; i < chars.Length; i++)
        {
            int fromCentre = i - RudderBarHalfWidth;
            bool filled = offset != 0 && Mathf.Sign(fromCentre) == Mathf.Sign(offset)
                          && Mathf.Abs(fromCentre) <= Mathf.Abs(offset);
            chars[i] = fromCentre == 0 ? '|' : (filled ? '#' : '-');
        }
        return new string(chars);
    }
}
