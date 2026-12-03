using UnityEngine;

public class StatusPulse : MotionHook
{
    const float Duration = 0.16f;
    const int ReturnToken = 1;

    static readonly Vector3 Peak = new Vector3(1.04f, 1.04f, 1f);
    static readonly Vector3 Rest = Vector3.one;

    [SerializeField] NavigationController navigation;
    [SerializeField] RectTransform target;

    NavigationState lastState;
    string lastDestination = string.Empty;
    bool hasLast;

    void Update()
    {
        if (navigation == null || target == null || UiMotion.Current == null)
            return;

        NavigationState state = navigation.State;
        string destination = navigation.DestinationId ?? string.Empty;
        if (!hasLast)
        {
            hasLast = true;
            lastState = state;
            lastDestination = destination;
            return;
        }

        bool arrived = state == NavigationState.Arrived && lastState != NavigationState.Arrived;
        bool routeChanged = state == NavigationState.Navigating
            && destination.Length > 0
            && destination != lastDestination;
        if (arrived || routeChanged)
            UiMotion.Current.PlayScale(target, Peak, Duration, this, ReturnToken);

        lastState = state;
        lastDestination = destination;
    }

    public override void OnMotionComplete(int token)
    {
        if (token == ReturnToken && UiMotion.Current != null && target != null)
            UiMotion.Current.PlayScale(target, Rest, Duration);
    }
}
