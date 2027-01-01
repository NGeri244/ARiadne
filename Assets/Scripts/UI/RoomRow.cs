using UnityEngine;
using UnityEngine.UI;
using TMPro;

// One room in the list.
public class RoomRow : MonoBehaviour
{
    static readonly Color Dark = new Color32(0x24, 0x15, 0x21, 0xff);
    static readonly Color Muted = new Color32(0x5c, 0x47, 0x57, 0xff);
    static readonly Color Plain = new Color32(0xf3, 0xe9, 0xf1, 0xff);
    static readonly Color PlainBadge = new Color32(0xe3, 0xd0, 0xde, 0xff);
    static readonly Color Accent = new Color32(0x4a, 0x21, 0x45, 0xff);
    static readonly Color OnAccent = new Color32(0xfb, 0xf1, 0xf8, 0xff);
    static readonly Color Thread = new Color32(0xff, 0xbd, 0x38, 0xff);

    [SerializeField] Button button;
    [SerializeField] Image background;
    [SerializeField] Image badge;
    [SerializeField] TMP_Text badgeLabel;
    [SerializeField] GameObject badgeIcon;
    [SerializeField] TMP_Text nameLabel;
    [SerializeField] TMP_Text distanceLabel;

    RoomList owner;
    int shownMeters;

    public string Id { get; private set; }

    public string RoomName { get; private set; }

    public float Meters { get; private set; }

    public void Bind(RoomList list, NavigationNode node)
    {
        if (owner == null)
            button.onClick.AddListener(HandleClick);

        owner = list;
        Id = node.id;
        RoomName = node.name;
        nameLabel.text = node.name;
        shownMeters = int.MinValue;

        string number = NumberIn(node.name);
        badgeLabel.text = number;
        badgeIcon.SetActive(number.Length == 0);
    }

    public void SetDistance(float meters)
    {
        Meters = meters < 0f ? float.MaxValue : meters;
        int whole = meters < 0f ? -1 : Mathf.RoundToInt(meters);
        if (whole == shownMeters)
            return;

        shownMeters = whole;
        if (whole < 0)
            distanceLabel.text = "\u2014";
        else
            distanceLabel.SetText("{0} m", whole);
    }

    public void SetLook(Sprite shape, bool highlighted)
    {
        background.sprite = shape;
        background.color = highlighted ? Accent : Plain;
        badge.color = highlighted ? Thread : PlainBadge;
        nameLabel.color = highlighted ? OnAccent : Dark;
        distanceLabel.color = highlighted ? Thread : Muted;
    }

    void HandleClick()
    {
        owner.Pick(Id);
    }

    // "Room 204" gives "204". Names without a number, or with a long one, show the door icon instead.
    static string NumberIn(string text)
    {
        int start = -1;
        for (int i = 0; i < text.Length; i++)
        {
            if (char.IsDigit(text[i]))
            {
                if (start < 0)
                    start = i;
            }
            else if (start >= 0)
            {
                return i - start <= 4 ? text.Substring(start, i - start) : string.Empty;
            }
        }

        return start >= 0 && text.Length - start <= 4 ? text.Substring(start) : string.Empty;
    }
}
