using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Lists the rooms by walking distance and filters them by name.
public class RoomList : MonoBehaviour
{
    const float RefreshInterval = 1f;
    const float RowPitch = 72f;
    const float FullRows = 4f;
    const float PeekRows = 4.5f;

    static readonly Comparison<RoomRow> ByDistance = (a, b) => a.Meters.CompareTo(b.Meters);

    [SerializeField] MapManager map;
    [SerializeField] NavigationController navigation;
    [SerializeField] TMP_InputField search;
    [SerializeField] ScrollRect scroll;
    [SerializeField] LayoutElement viewport;
    [SerializeField] RoomRow template;
    [SerializeField] TMP_Text empty;
    [SerializeField] Sprite onlyShape;
    [SerializeField] Sprite firstShape;
    [SerializeField] Sprite middleShape;
    [SerializeField] Sprite lastShape;

    readonly List<RoomRow> rows = new List<RoomRow>(16);
    readonly List<RoomRow> listed = new List<RoomRow>(16);
    float refreshTimer;

    void Awake()
    {
        template.gameObject.SetActive(false);
        search.onValueChanged.AddListener(Filter);
    }

    void OnEnable()
    {
        map.GraphChanged += Rebuild;
        search.SetTextWithoutNotify(string.Empty);
        Rebuild();
        scroll.verticalNormalizedPosition = 1f;
    }

    void OnDisable()
    {
        map.GraphChanged -= Rebuild;
    }

    void Update()
    {
        refreshTimer -= Time.deltaTime;
        if (refreshTimer > 0f)
            return;

        refreshTimer = RefreshInterval;
        for (int i = 0; i < listed.Count; i++)
            listed[i].SetDistance(navigation.DistanceTo(listed[i].Id));
    }

    public void Pick(string id)
    {
        navigation.SetDestination(id);
    }

    // Rows are reused, so opening the list again creates nothing new.
    void Rebuild()
    {
        IReadOnlyList<NavigationNode> rooms = map.Destinations;
        while (rows.Count < rooms.Count)
            rows.Add(Instantiate(template, template.transform.parent));

        listed.Clear();
        for (int i = 0; i < rows.Count; i++)
        {
            if (i >= rooms.Count)
            {
                rows[i].gameObject.SetActive(false);
                continue;
            }

            rows[i].Bind(this, rooms[i]);
            rows[i].SetDistance(navigation.DistanceTo(rooms[i].id));
            listed.Add(rows[i]);
        }

        listed.Sort(ByDistance);
        for (int i = 0; i < listed.Count; i++)
            listed[i].transform.SetSiblingIndex(i + 1);

        refreshTimer = RefreshInterval;
        Filter(search.text);
    }

    void Filter(string query)
    {
        int matches = 0;
        for (int i = 0; i < listed.Count; i++)
        {
            bool match = Matches(listed[i].RoomName, query);
            listed[i].gameObject.SetActive(match);
            if (match)
                matches++;
        }

        int index = 0;
        for (int i = 0; i < listed.Count; i++)
        {
            if (!listed[i].gameObject.activeSelf)
                continue;

            Sprite shape = middleShape;
            if (matches == 1)
                shape = onlyShape;
            else if (index == 0)
                shape = firstShape;
            else if (index == matches - 1)
                shape = lastShape;

            listed[i].SetLook(shape, index == 0);
            index++;
        }

        empty.gameObject.SetActive(matches == 0);
        if (matches == 0)
            empty.text = listed.Count == 0 ? "No rooms yet. Record a map from the menu." : "No room with that name.";

        // A cut off row shows that the list scrolls.
        float shown = matches > FullRows ? PeekRows : Mathf.Max(1, matches);
        viewport.preferredHeight = shown * RowPitch - 4f;
    }

    // Ignores case and accents, so "eloado" finds "Előadó".
    static bool Matches(string text, string query)
    {
        if (string.IsNullOrWhiteSpace(query))
            return true;

        return CultureInfo.InvariantCulture.CompareInfo.IndexOf(
            text, query.Trim(), CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0;
    }
}
