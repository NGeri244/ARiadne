using UnityEngine;
using UnityEngine.UI;
using TMPro;

// The card at the top of the screen that announces the next turn.
public class TurnCard : MonoBehaviour
{
    const float NowMeters = 1.5f;

    [SerializeField] MapManager map;
    [SerializeField] NavigationController navigation;
    [SerializeField] Image icon;
    [SerializeField] TMP_Text title;
    [SerializeField] TMP_Text detail;
    [SerializeField] Sprite straight;
    [SerializeField] Sprite left;
    [SerializeField] Sprite right;
    [SerializeField] Sprite around;

    TurnKind shownTurn;
    TurnKind shownFollowing;
    int shownMeters;
    string shownRoom;

    void OnEnable()
    {
        shownMeters = int.MinValue;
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

        TurnKind turn = navigation.Turn;
        TurnKind following = navigation.FollowingTurn;
        string room = navigation.DestinationId;

        // Zero stands for a turn that is right ahead.
        int meters = 0;
        if (turn == TurnKind.Straight || navigation.TurnMeters >= NowMeters)
            meters = Mathf.Max(1, Mathf.RoundToInt(navigation.TurnMeters));

        if (turn == shownTurn && following == shownFollowing && meters == shownMeters && room == shownRoom)
            return;

        shownTurn = turn;
        shownFollowing = following;
        shownMeters = meters;
        shownRoom = room;
        Write(turn, following, meters, RoomName(room));
    }

    void Write(TurnKind turn, TurnKind following, int meters, string room)
    {
        switch (turn)
        {
            case TurnKind.Around:
                icon.sprite = around;
                title.text = "Turn around";
                detail.text = "The path starts behind you";
                return;
            case TurnKind.Left:
                icon.sprite = left;
                if (meters == 0)
                    title.text = "Turn left";
                else
                    title.SetText("Left in {0} m", meters);
                break;
            case TurnKind.Right:
                icon.sprite = right;
                if (meters == 0)
                    title.text = "Turn right";
                else
                    title.SetText("Right in {0} m", meters);
                break;
            default:
                icon.sprite = straight;
                title.text = "Straight on";
                detail.text = room + " is ahead";
                return;
        }

        switch (following)
        {
            case TurnKind.Left:
                detail.text = "Then turn left";
                break;
            case TurnKind.Right:
                detail.text = "Then turn right";
                break;
            default:
                detail.text = "Then " + room + " is ahead";
                break;
        }
    }

    string RoomName(string id)
    {
        return map.Nodes.TryGetValue(id, out NavigationNode node) ? node.name : string.Empty;
    }
}
