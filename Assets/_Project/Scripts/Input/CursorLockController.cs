using UnityEngine;
using UnityEngine.InputSystem;

// JOB: hide and lock the mouse cursor while playing.
// Esc frees the cursor, clicking in the game window locks it again.
public class CursorLockController : MonoBehaviour
{
    void Start()
    {
        Lock(true);
    }

    void Update()
    {
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            Lock(false);
        else if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            Lock(true);
    }

    static void Lock(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }
}
