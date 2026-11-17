using UnityEngine;
using UnityEngine.EventSystems;

public class QrPress : MonoBehaviour, IPointerDownHandler
{
    public enum Kind
    {
        Show,
        Scan,
        Close
    }

    [SerializeField] QrPanel panel;
    [SerializeField] Kind kind;

    public void OnPointerDown(PointerEventData eventData)
    {
        if (panel == null)
            return;

        if (kind == Kind.Show)
            panel.ShowCode();
        else if (kind == Kind.Scan)
            panel.Scan();
        else
            panel.Close();
    }
}
