using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;

// Decides which parts of the HUD are visible and connects the buttons to the rest of the app.
public class HudScreens : MonoBehaviour
{
    enum Page
    {
        None,
        Start,
        Rooms,
        Navigate,
        Arrived,
        Lost,
        Menu,
        Record,
        Share
    }

    const string AppName = "ARiadne";
    const string PositionSet = "Position set";
    const string NoRoute = "No route found";

    [Header("App")]
    [SerializeField] MapManager map;
    [SerializeField] GraphAligner aligner;
    [SerializeField] NavigationController navigation;
    [SerializeField] PathVisualizer visualizer;
    [SerializeField] ChevronPool chevrons;
    [SerializeField] QrPanel qr;

    [Header("Panels")]
    [SerializeField] HudPanel dimmer;
    [SerializeField] HudPanel topBar;
    [SerializeField] HudPanel startSheet;
    [SerializeField] HudPanel roomsSheet;
    [SerializeField] HudPanel turnCard;
    [SerializeField] HudPanel sideControls;
    [SerializeField] HudPanel routeSheet;
    [SerializeField] HudPanel arrivedSheet;
    [SerializeField] HudPanel lostSheet;
    [SerializeField] HudPanel menuSheet;
    [SerializeField] HudPanel recordBar;
    [SerializeField] HudPanel recordSheet;
    [SerializeField] HudPanel shareSheet;

    [Header("Buttons")]
    [SerializeField] Button menuButton;
    [SerializeField] Button placeButton;
    [SerializeField] Button stopButton;
    [SerializeField] Button pathButton;
    [SerializeField] Button replaceButton;
    [SerializeField] Button anotherRoomButton;
    [SerializeField] Button wayBackButton;
    [SerializeField] Button lostReplaceButton;
    [SerializeField] Toggle menuPathToggle;
    [SerializeField] Button menuReplaceButton;
    [SerializeField] Button menuRecordButton;
    [SerializeField] Button menuShareButton;
    [SerializeField] Button menuCloseButton;
    [SerializeField] Button recordDoneButton;
    [SerializeField] Button shareScanButton;
    [SerializeField] Button shareCloseButton;

    [Header("Content")]
    [SerializeField] TMP_Text pillLabel;
    [SerializeField] TMP_Text arrivedRoom;
    [SerializeField] Image pathIcon;
    [SerializeField] Sprite pathShownIcon;
    [SerializeField] Sprite pathHiddenIcon;

    Page overlay;
    Page page;
    bool pathVisible = true;

    void Awake()
    {
        menuButton.onClick.AddListener(() => overlay = Page.Menu);
        placeButton.onClick.AddListener(aligner.AlignInFrontOfCamera);
        stopButton.onClick.AddListener(LeaveRoute);
        pathButton.onClick.AddListener(() => SetPathVisible(!pathVisible));
        replaceButton.onClick.AddListener(PlaceAgain);
        anotherRoomButton.onClick.AddListener(LeaveRoute);
        wayBackButton.onClick.AddListener(FollowBack);
        lostReplaceButton.onClick.AddListener(PlaceAgain);
        menuPathToggle.onValueChanged.AddListener(SetPathVisible);
        menuReplaceButton.onClick.AddListener(PlaceAgain);
        menuRecordButton.onClick.AddListener(OpenRecord);
        menuShareButton.onClick.AddListener(() => overlay = Page.Share);
        menuCloseButton.onClick.AddListener(CloseOverlay);
        recordDoneButton.onClick.AddListener(CloseOverlay);
        shareScanButton.onClick.AddListener(qr.Scan);
        shareCloseButton.onClick.AddListener(CloseOverlay);
    }

    void Start()
    {
        // The default threshold is a few pixels, so on a dense phone screen many taps in the room list would count as drags.
        if (EventSystem.current != null)
            EventSystem.current.pixelDragThreshold = Mathf.Max(10, Mathf.RoundToInt(Screen.dpi * 0.06f));

        Apply(CurrentPage(), true);
    }

    void Update()
    {
        // On Android the system back gesture arrives as the Escape key.
        if (overlay != Page.None && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            CloseOverlay();
    }

    void LateUpdate()
    {
        Page next = CurrentPage();
        if (next != page)
            Apply(next, false);
        else if (page == Page.Rooms)
            SetPill();
    }

    Page CurrentPage()
    {
        if (overlay == Page.Menu || overlay == Page.Share)
            return overlay;

        switch (navigation.State)
        {
            case NavigationState.NotPlaced:
                return Page.Start;
            case NavigationState.TrackingLost:
                return Page.Lost;
        }

        if (overlay == Page.Record)
            return Page.Record;

        switch (navigation.State)
        {
            case NavigationState.Navigating:
                return Page.Navigate;
            case NavigationState.Arrived:
                return Page.Arrived;
            default:
                return Page.Rooms;
        }
    }

    void Apply(Page next, bool instant)
    {
        page = next;
        if (page == Page.Arrived)
            FillArrived();
        SetPill();

        dimmer.SetShown(page == Page.Lost || page == Page.Menu, instant);
        topBar.SetShown(page == Page.Start || page == Page.Rooms || page == Page.Lost, instant);
        startSheet.SetShown(page == Page.Start, instant);
        roomsSheet.SetShown(page == Page.Rooms, instant);
        turnCard.SetShown(page == Page.Navigate, instant);
        sideControls.SetShown(page == Page.Navigate, instant);
        routeSheet.SetShown(page == Page.Navigate, instant);
        arrivedSheet.SetShown(page == Page.Arrived, instant);
        lostSheet.SetShown(page == Page.Lost, instant);
        menuSheet.SetShown(page == Page.Menu, instant);
        recordBar.SetShown(page == Page.Record, instant);
        recordSheet.SetShown(page == Page.Record, instant);
        shareSheet.SetShown(page == Page.Share, instant);
    }

    void SetPill()
    {
        string next = AppName;
        if (page == Page.Rooms)
            next = navigation.NoRoute ? NoRoute : PositionSet;

        if (!ReferenceEquals(pillLabel.text, next))
            pillLabel.text = next;
    }

    void FillArrived()
    {
        string id = navigation.DestinationId;
        arrivedRoom.text = map.Nodes.TryGetValue(id, out NavigationNode room) ? room.name : string.Empty;
        wayBackButton.gameObject.SetActive(map.AllNodes.Count > 0 && map.AllNodes[0].id != id);
    }

    // The first point of the map is where the survey began, which is usually the entrance.
    void FollowBack()
    {
        if (map.AllNodes.Count > 0)
            navigation.SetDestination(map.AllNodes[0].id);
    }

    void LeaveRoute()
    {
        navigation.SetDestination(string.Empty);
    }

    void PlaceAgain()
    {
        overlay = Page.None;
        aligner.ResetAlignment();
    }

    void OpenRecord()
    {
        navigation.SetDestination(string.Empty);
        overlay = Page.Record;
    }

    void CloseOverlay()
    {
        overlay = Page.None;
    }

    void SetPathVisible(bool value)
    {
        if (pathVisible == value)
            return;

        pathVisible = value;
        pathIcon.sprite = value ? pathShownIcon : pathHiddenIcon;
        menuPathToggle.SetIsOnWithoutNotify(value);
        menuPathToggle.GetComponent<SwitchKnob>().Refresh();
        visualizer.SetSuppressed(!value);
        chevrons.SetSuppressed(!value);
        if (value)
            navigation.RefreshRoute();
    }
}
