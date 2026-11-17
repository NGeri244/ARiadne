using UnityEngine;
using UnityEngine.EventSystems;

public class SurveyPress : MonoBehaviour, IPointerDownHandler
{
    public enum Kind
    {
        Add,
        Branch,
        Undo
    }

    [SerializeField] SurveyPanel panel;
    [SerializeField] Kind kind;

    public void OnPointerDown(PointerEventData eventData)
    {
        if (panel == null)
            return;

        if (kind == Kind.Add)
            panel.Add();
        else if (kind == Kind.Branch)
            panel.Branch();
        else
            panel.Undo();
    }
}
