using UnityEngine;

// JOB: draw a small dot in the middle of the screen, so you can see what you're aiming at.
// Uses OnGUI (quick debug UI), like the interaction prompt. We'll replace both with real UI later.
public class CrosshairUI : MonoBehaviour
{
    [SerializeField] float size = 6f;
    [SerializeField] Color color = Color.white;

    Texture2D dot;

    void OnGUI()
    {
        if (Cursor.lockState != CursorLockMode.Locked)
            return;

        if (dot == null)
        {
            dot = new Texture2D(1, 1);
            dot.SetPixel(0, 0, Color.white);
            dot.Apply();
        }

        Rect area = new Rect((Screen.width - size) / 2f, (Screen.height - size) / 2f, size, size);
        GUI.color = color;
        GUI.DrawTexture(area, dot);
        GUI.color = Color.white;
    }
}
