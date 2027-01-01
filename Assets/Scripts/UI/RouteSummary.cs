using UnityEngine;
using TMPro;

// The sheet shown while navigating: remaining distance, destination and progress along the thread.
public class RouteSummary : MonoBehaviour
{
    [SerializeField] MapManager map;
    [SerializeField] NavigationController navigation;
    [SerializeField] TMP_Text distance;
    [SerializeField] TMP_Text room;
    [SerializeField] ThreadProgress thread;

    int shownMeters;
    string shownRoom;

    void OnEnable()
    {
        shownMeters = -1;
        shownRoom = null;
        navigation.RouteChanged += Refresh;
        Refresh();
    }

    void OnDisable()
    {
        navigation.RouteChanged -= Refresh;
    }

    void Refresh()
    {
        if (navigation.RemainingMeters < 0f)
            return;

        int meters = Mathf.RoundToInt(navigation.RemainingMeters);
        if (meters != shownMeters)
        {
            shownMeters = meters;
            distance.SetText("{0} m", meters);
        }

        string id = navigation.DestinationId;
        bool newRoute = id != shownRoom;
        if (newRoute)
        {
            shownRoom = id;
            room.text = map.Nodes.TryGetValue(id, out NavigationNode node) ? "to " + node.name : string.Empty;
        }

        thread.SetProgress(navigation.Progress, newRoute);
    }
}
