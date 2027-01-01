using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.ARFoundation;

public class NavigationController : MonoBehaviour
{
    const float RecalculateInterval = 0.5f;
    const float TrackingLossGrace = 0.75f;
    const float ArrivalRadius = 1.2f;
    const float RedrawStep = 0.05f;
    const float WalkSampleInterval = 0.25f;
    const float MinWalkStep = 0.05f;
    const float WrongWayLimit = 1f;
    const float ShortApproach = 0.75f;
    const float BehindEnter = 120f;
    const float BehindLeave = 95f;

    [SerializeField] MapManager map;
    [SerializeField] GraphAligner aligner;
    [SerializeField] PathVisualizer visualizer;
    [SerializeField] ChevronPool chevrons;

    readonly List<Vector3> nodePath = new List<Vector3>(PathVisualizer.Capacity);
    readonly List<Vector3> route = new List<Vector3>(PathVisualizer.Capacity + 1);
    readonly List<Vector3> probePath = new List<Vector3>(PathVisualizer.Capacity);
    readonly List<Vector3> probeRoute = new List<Vector3>(PathVisualizer.Capacity + 1);

    string destinationId = string.Empty;
    string startId;
    float recalculateTimer;
    float trackingLostFor;
    Vector3 lastDrawnViewer;
    float longestRemaining;

    float walkSampleTimer;
    bool hasWalkSample;
    Vector3 lastWalkSample;
    float wrongWayFor;

    public string DestinationId => destinationId;

    public NavigationState State { get; private set; } = NavigationState.NotPlaced;

    public float RemainingMeters { get; private set; } = -1f;

    // Walked share of the current route, from 0 to 1.
    public float Progress => longestRemaining > 0f && RemainingMeters >= 0f ? Mathf.Clamp01(1f - RemainingMeters / longestRemaining) : 0f;

    public TurnKind Turn { get; private set; }

    public float TurnMeters { get; private set; }

    // The turn that follows the next one. Straight means the destination comes next.
    public TurnKind FollowingTurn { get; private set; }

    // True after the chosen room turned out to be unreachable, until another room is chosen.
    public bool NoRoute { get; private set; }

    public event Action RouteChanged;

    void OnEnable()
    {
        if (map != null)
            map.GraphChanged += ClearDestination;

        if (aligner == null)
            return;

        aligner.Aligned += HandleAligned;
        aligner.AlignmentReset += HandleAlignmentReset;
    }

    void OnDisable()
    {
        if (map != null)
            map.GraphChanged -= ClearDestination;

        if (aligner == null)
            return;

        aligner.Aligned -= HandleAligned;
        aligner.AlignmentReset -= HandleAlignmentReset;
    }

    public void RefreshRoute()
    {
        startId = null;
        recalculateTimer = 0f;
    }

    public void SetDestination(string nodeId)
    {
        destinationId = nodeId ?? string.Empty;
        startId = null;
        recalculateTimer = 0f;
        longestRemaining = 0f;
        NoRoute = false;

        if (State == NavigationState.NotPlaced || State == NavigationState.TrackingLost)
            return;

        HideRoute();
        StartRoute();
    }

    void ClearDestination()
    {
        SetDestination(string.Empty);
    }

    // Walking distance from the viewer to a room, or -1 when it cannot be reached.
    public float DistanceTo(string nodeId)
    {
        if (map == null || aligner == null || !aligner.TryGetViewerPosition(out Vector3 viewer))
            return -1f;

        if (!AStarPathfinder.FindPath(FindNearestNodeId(viewer), nodeId, map.Nodes, probePath))
            return -1f;

        BuildRoute(viewer, probePath, probeRoute);
        return PolylineLength(probeRoute);
    }

    // Searches right away so the screen goes straight from the room list to the route.
    void StartRoute()
    {
        State = NavigationState.ChooseDestination;
        if (destinationId.Length == 0 || map == null || aligner == null || !aligner.TryGetViewerPosition(out Vector3 viewer))
            return;

        recalculateTimer = RecalculateInterval;
        Recalculate(viewer);
    }

    void HandleAligned()
    {
        startId = null;
        recalculateTimer = 0f;
        trackingLostFor = 0f;
        longestRemaining = 0f;
        ResetWalkTracking();
        StartRoute();
    }

    void HandleAlignmentReset()
    {
        startId = null;
        HideRoute();
        State = NavigationState.NotPlaced;
    }

    void Update()
    {
        // An arrival stays on screen until the next choice, even when the viewer walks on into the room.
        if (State == NavigationState.NotPlaced || State == NavigationState.Arrived || map == null || aligner == null)
            return;

        if (!UpdateTracking())
            return;

        if (destinationId.Length == 0 || !aligner.TryGetViewerPosition(out Vector3 viewer))
            return;

        UpdateWrongWay(viewer);

        recalculateTimer -= Time.deltaTime;
        if (recalculateTimer <= 0f)
        {
            recalculateTimer = RecalculateInterval;
            Recalculate(viewer);
        }
        else if (State == NavigationState.Navigating
            && (viewer - lastDrawnViewer).sqrMagnitude >= RedrawStep * RedrawStep)
        {
            Redraw(viewer);
        }
    }

    // Hides the route after a short loss of tracking and brings it back once tracking returns.
    bool UpdateTracking()
    {
        if (ARSession.state != ARSessionState.SessionInitializing)
        {
            trackingLostFor = 0f;
            if (State == NavigationState.TrackingLost)
            {
                State = NavigationState.ChooseDestination;
                recalculateTimer = 0f;
                ResetWalkTracking();
            }

            return true;
        }

        trackingLostFor += Time.deltaTime;
        if (trackingLostFor >= TrackingLossGrace && State != NavigationState.TrackingLost)
        {
            HideRoute();
            State = NavigationState.TrackingLost;
        }

        return false;
    }

    void Recalculate(Vector3 viewer)
    {
        if (!map.Nodes.TryGetValue(destinationId, out NavigationNode destination) || destination == null)
        {
            GiveUpRoute();
            return;
        }

        if (FlatSqrDistance(viewer, destination.position) <= ArrivalRadius * ArrivalRadius)
        {
            HideRoute();
            State = NavigationState.Arrived;
            return;
        }

        string nearestId = FindNearestNodeId(viewer);
        if (nearestId != startId)
        {
            startId = nearestId;
            if (!AStarPathfinder.FindPath(startId, destinationId, map.Nodes, nodePath))
                nodePath.Clear();
        }

        if (nodePath.Count == 0)
        {
            GiveUpRoute();
            return;
        }

        Redraw(viewer);
    }

    void GiveUpRoute()
    {
        HideRoute();
        destinationId = string.Empty;
        NoRoute = true;
        State = NavigationState.ChooseDestination;
    }

    void Redraw(Vector3 viewer)
    {
        lastDrawnViewer = viewer;
        bool passedFirst = BuildRoute(viewer, nodePath, route);

        if (visualizer != null)
            visualizer.ShowPath(route);
        if (chevrons != null)
            chevrons.Show(route);

        RemainingMeters = PolylineLength(route);
        longestRemaining = Mathf.Max(longestRemaining, RemainingMeters);
        UpdateTurns(passedFirst);
        State = NavigationState.Navigating;
        RouteChanged?.Invoke();
    }

    // The drawn route starts at the viewer and drops the first node once the viewer has walked past it.
    static bool BuildRoute(Vector3 viewer, List<Vector3> nodes, List<Vector3> result)
    {
        result.Clear();
        result.Add(viewer);

        bool passedFirst = nodes.Count > 1 && Vector3.Dot(viewer - nodes[0], nodes[1] - nodes[0]) > 0f;
        for (int i = passedFirst ? 1 : 0; i < nodes.Count; i++)
            result.Add(nodes[i]);
        return passedFirst;
    }

    void UpdateTurns(bool passedFirst)
    {
        FollowingTurn = TurnKind.Straight;
        bool hasHeading = aligner.TryGetViewerHeading(out Vector3 heading);
        Vector3 ahead = route[1] - route[0];

        if (hasHeading && ahead.sqrMagnitude > ShortApproach * ShortApproach)
        {
            float limit = Turn == TurnKind.Around ? BehindLeave : BehindEnter;
            if (Vector3.Angle(heading, ahead) > limit)
            {
                Turn = TurnKind.Around;
                TurnMeters = 0f;
                return;
            }
        }

        // Close to a point, the line from the viewer to it says little about the walking direction.
        Vector3 approach = ahead;
        if (passedFirst)
            approach = nodePath[1] - nodePath[0];
        else if (ahead.sqrMagnitude < ShortApproach * ShortApproach)
            approach = hasHeading ? heading : Vector3.zero;

        Turn = TurnGuide.Find(route, 0, approach, out int corner, out float meters);
        TurnMeters = meters;
        if (Turn != TurnKind.Straight)
            FollowingTurn = TurnGuide.Find(route, corner, Vector3.zero, out _, out _);
    }

    // Forces an early recalculation when the viewer keeps walking away from the next point of the route.
    void UpdateWrongWay(Vector3 viewer)
    {
        walkSampleTimer -= Time.deltaTime;
        if (walkSampleTimer > 0f)
            return;

        walkSampleTimer = WalkSampleInterval;
        if (!hasWalkSample)
        {
            lastWalkSample = viewer;
            hasWalkSample = true;
            return;
        }

        Vector3 step = viewer - lastWalkSample;
        lastWalkSample = viewer;

        bool walking = step.sqrMagnitude >= MinWalkStep * MinWalkStep;
        bool away = walking && route.Count > 1 && Vector3.Dot(step, route[1] - route[0]) < 0f;
        wrongWayFor = away ? wrongWayFor + WalkSampleInterval : 0f;
        if (wrongWayFor < WrongWayLimit)
            return;

        wrongWayFor = 0f;
        startId = null;
        recalculateTimer = 0f;
    }

    void ResetWalkTracking()
    {
        walkSampleTimer = 0f;
        hasWalkSample = false;
        wrongWayFor = 0f;
    }

    string FindNearestNodeId(Vector3 viewer)
    {
        IReadOnlyList<NavigationNode> nodes = map.AllNodes;
        string nearestId = null;
        float nearestSqr = float.MaxValue;

        for (int i = 0; i < nodes.Count; i++)
        {
            NavigationNode node = nodes[i];
            if (node == null || string.IsNullOrEmpty(node.id))
                continue;

            float sqr = FlatSqrDistance(viewer, node.position);
            if (sqr < nearestSqr)
            {
                nearestSqr = sqr;
                nearestId = node.id;
            }
        }

        return nearestId;
    }

    void HideRoute()
    {
        route.Clear();
        if (visualizer != null)
            visualizer.Hide();
        if (chevrons != null)
            chevrons.Hide();

        if (RemainingMeters < 0f)
            return;

        RemainingMeters = -1f;
        RouteChanged?.Invoke();
    }

    static float FlatSqrDistance(Vector3 a, Vector3 b)
    {
        float dx = a.x - b.x;
        float dz = a.z - b.z;
        return dx * dx + dz * dz;
    }

    static float PolylineLength(List<Vector3> points)
    {
        float length = 0f;
        for (int i = 1; i < points.Count; i++)
            length += Vector3.Distance(points[i - 1], points[i]);
        return length;
    }
}
