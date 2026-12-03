using UnityEngine;
using UnityEngine.EventSystems;
using TMPro;

public class PathVisibilityToggle : MonoBehaviour, IPointerDownHandler
{
    static readonly string Shown = "Path on";
    static readonly string Hidden = "Path off";

    [SerializeField] PathVisualizer visualizer;
    [SerializeField] ChevronPool chevrons;
    [SerializeField] NavigationController navigation;
    [SerializeField] TMP_Text label;

    bool visible = true;

    public void OnPointerDown(PointerEventData eventData)
    {
        visible = !visible;
        if (label != null)
            label.text = visible ? Shown : Hidden;
        if (visualizer != null)
            visualizer.SetSuppressed(!visible);
        if (chevrons != null)
            chevrons.SetSuppressed(!visible);
        if (visible && navigation != null)
            navigation.RefreshRoute();
    }
}
