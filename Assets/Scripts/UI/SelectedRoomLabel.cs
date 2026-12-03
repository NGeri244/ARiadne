using UnityEngine;
using TMPro;

public class SelectedRoomLabel : MonoBehaviour
{
    static readonly string Empty = "Choose a room";

    [SerializeField] NavigationController navigation;
    [SerializeField] MapManager map;
    [SerializeField] TMP_Text label;

    string shownId = "\0";

    void Update()
    {
        if (label == null || navigation == null)
            return;

        string id = navigation.DestinationId ?? string.Empty;
        if (id == shownId)
            return;

        shownId = id;
        if (id.Length == 0 || map == null || !map.Nodes.TryGetValue(id, out NavigationNode node) || node == null)
        {
            label.text = Empty;
            return;
        }

        label.text = node.name;
    }
}
