using UnityEngine;
using TMPro;

public class NavigationStatusLabel : MonoBehaviour
{
    static readonly string Prompt = "Tap Start here, then choose a room";
    static readonly string RoomSelected = "Room selected. Tap Start here";
    static readonly string ChooseRoom = "Placed. Choose a room";
    static readonly string Navigating = "Navigating";
    static readonly string Arrived = "You have arrived";
    static readonly string Lost = "Tracking lost. Point the camera around slowly";

    [SerializeField] NavigationController navigation;
    [SerializeField] TMP_Text label;

    string shown;

    void OnEnable()
    {
        shown = null;
        Apply();
    }

    void Update()
    {
        Apply();
    }

    void Apply()
    {
        if (label == null || navigation == null)
            return;

        string next;
        switch (navigation.State)
        {
            case NavigationState.ChooseDestination:
                next = ChooseRoom;
                break;
            case NavigationState.Navigating:
                next = Navigating;
                break;
            case NavigationState.Arrived:
                next = Arrived;
                break;
            case NavigationState.TrackingLost:
                next = Lost;
                break;
            default:
                next = string.IsNullOrEmpty(navigation.DestinationId) ? Prompt : RoomSelected;
                break;
        }

        if (ReferenceEquals(shown, next))
            return;

        shown = next;
        label.text = next;
    }
}
