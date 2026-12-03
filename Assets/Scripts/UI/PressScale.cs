using UnityEngine;
using UnityEngine.EventSystems;

public class PressScale : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
{
    const float Pressed = 0.96f;
    const float Duration = 0.08f;

    static readonly Vector3 Down = new Vector3(Pressed, Pressed, 1f);
    static readonly Vector3 Up = Vector3.one;

    public void OnPointerDown(PointerEventData eventData)
    {
        if (UiMotion.Current != null)
            UiMotion.Current.PlayScale(transform, Down, Duration);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (UiMotion.Current != null)
            UiMotion.Current.PlayScale(transform, Up, Duration);
    }
}
