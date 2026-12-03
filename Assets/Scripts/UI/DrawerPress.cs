using UnityEngine;
using UnityEngine.EventSystems;

public class DrawerPress : MonoBehaviour, IPointerDownHandler
{
    public enum Kind
    {
        Open,
        Close
    }

    [SerializeField] SideDrawer drawer;
    [SerializeField] Kind kind;

    public void OnPointerDown(PointerEventData eventData)
    {
        if (drawer == null)
            return;

        if (kind == Kind.Open)
            drawer.Open();
        else
            drawer.Close();
    }
}
