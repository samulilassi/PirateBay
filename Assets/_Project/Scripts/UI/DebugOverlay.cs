using UnityEngine;
using UnityEngine.InputSystem;

// JOB: a small developer readout in the top-right corner (toggle with F3), so we can SEE what the
// game thinks is happening: which keys arrive, whether you're crouching, grounded, drunk, etc.
// Debug-only: it reads the keyboard directly, which is fine for a developer tool.
public class DebugOverlay : MonoBehaviour
{
    [SerializeField] bool visible = true;
    [SerializeField] int fontSize = 15;
    [SerializeField] Vector2 boxSize = new Vector2(330f, 210f);
    [SerializeField] float margin = 10f;

    PlayerInputReader input;
    PlayerCrouch crouch;
    PlayerMotor motor;
    PlayerDrunkenness drunkenness;
    PlayerDrinking drinking;
    CharacterController controller;
    GUIStyle style;

    void Start()
    {
        // Find the local player's parts (there's only one player for now).
        input = FindFirstObjectByType<PlayerInputReader>();
        if (input == null)
            return;
        crouch = input.GetComponent<PlayerCrouch>();
        motor = input.GetComponent<PlayerMotor>();
        drunkenness = input.GetComponent<PlayerDrunkenness>();
        drinking = input.GetComponent<PlayerDrinking>();
        controller = input.GetComponent<CharacterController>();
    }

    void Update()
    {
        if (Keyboard.current != null && Keyboard.current.f3Key.wasPressedThisFrame)
            visible = !visible;
    }

    void OnGUI()
    {
        if (!visible || input == null)
            return;

        if (style == null)
        {
            style = new GUIStyle(GUI.skin.box) { fontSize = fontSize, alignment = TextAnchor.UpperLeft };
            style.normal.textColor = Color.white;
        }

        Keyboard kb = Keyboard.current;
        PlayerCommands cmd = input.Current;
        string text =
            "DEBUG (F3 to hide)\n" +
            $"Keys held - Left Ctrl: {Yes(kb != null && kb.leftCtrlKey.isPressed)}   C: {Yes(kb != null && kb.cKey.isPressed)}\n" +
            $"Crouch command: {Yes(cmd.CrouchHeld)}\n" +
            (crouch != null ? $"Crouching: {Yes(crouch.IsCrouching)}   stand amount: {crouch.StandAmount:0.00}\n" : "No PlayerCrouch!\n") +
            (controller != null ? $"Body height: {controller.height:0.00} m   enabled: {Yes(controller.enabled)}\n" : "") +
            (motor != null ? $"Grounded: {Yes(motor.IsGrounded)}   speed: {motor.WalkSpeed:0.0} m/s\n" : "") +
            $"Look: yaw {cmd.LookYaw:0}°  pitch {cmd.LookPitch:0}°\n" +
            (drunkenness != null ? $"Drunk: {drunkenness.Level:0.00}\n" : "No PlayerDrunkenness!\n") +
            (drinking != null ? $"Drinking: {Yes(drinking.IsDrinking)} {drinking.Progress:0.00}\n" : "No PlayerDrinking!\n") +
            $"FPS: {1f / Mathf.Max(Time.smoothDeltaTime, 0.0001f):0}";

        GUI.Box(new Rect(Screen.width - boxSize.x - margin, margin, boxSize.x, boxSize.y), text, style);
    }

    static string Yes(bool value) => value ? "YES" : "no";
}
