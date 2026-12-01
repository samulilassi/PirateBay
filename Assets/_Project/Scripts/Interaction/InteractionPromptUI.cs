using UnityEngine;

// JOB: show the "Press E to ..." text at the bottom of the screen.
// Uses OnGUI, Unity's quick debug UI. Fine for a prototype; we'll replace it with real UI later.
public class InteractionPromptUI : MonoBehaviour
{
    [SerializeField] PlayerInteractor interactor;

    [SerializeField] int fontSize = 22;
    [SerializeField] float bottomMargin = 80f;
    [SerializeField] float boxHeight = 40f;

    GUIStyle style;

    void OnGUI()
    {
        if (interactor == null || interactor.CurrentTarget == null)
            return;

        if (style == null)
        {
            style = new GUIStyle(GUI.skin.label)
            {
                fontSize = fontSize,
                alignment = TextAnchor.MiddleCenter,
            };
            style.normal.textColor = Color.white;
        }

        string text = interactor.CurrentTarget.GetPrompt(interactor.gameObject);
        Rect area = new Rect(0f, Screen.height - bottomMargin, Screen.width, boxHeight);
        GUI.Label(area, text, style);
    }
}
