using UnityEngine;
using UnityEngine.EventSystems;

public class HudModePress : MonoBehaviour, IPointerDownHandler
{
    public enum Kind
    {
        Navigate,
        Survey
    }

    [SerializeField] HudModeSwitch mode;
    [SerializeField] Kind kind;

    public void OnPointerDown(PointerEventData eventData)
    {
        if (mode == null)
            return;

        if (kind == Kind.Navigate)
            mode.ShowNavigate();
        else
            mode.ShowSurvey();
    }
}
