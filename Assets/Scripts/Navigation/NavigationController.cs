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

    [SerializeField] MapManager map;
    [SerializeField] GraphAligner aligner;
    [SerializeField] PathVisualizer visualizer;
    [SerializeField] ChevronPool chevrons;

    readonly List<Vector3> nodePath = new List<Vector3>(PathVisualizer.Capacity);
    readonly List<Vector3> route = new List<Vector3>(PathVisualizer.Capacity + 1);

    string destinationId = string.Empty;
    string startId;
    float recalculateTimer;
    float trackingLostFor;
    Vector3 lastDrawnViewer;

    float walkSampleTimer;
    bool hasWalkSample;
    Vector3 lastWalkSample;
    float wrongWayFor;

    public string DestinationId => destinationId;

    public NavigationState State { get; private set; } = NavigationState.NotPlaced;

    public float RemainingMeters { get; private set; } = -1f;

    public event Action RouteChanged;

    void OnEnable()
    {
        if (aligner == null)
            return;

        aligner.Aligned += HandleAligned;
        aligner.AlignmentReset += HandleAlignmentReset;
    }

    void OnDisable()
    {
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

        if (State == NavigationState.NotPlaced || State == NavigationState.TrackingLost)
            return;

        if (destinationId.Length == 0)
        {
            HideRoute();
            State = NavigationState.ChooseDestination;
        }
    }

    void HandleAligned()
    {
        startId = null;
        recalculateTimer = 0f;
        trackingLostFor = 0f;
        ResetWalkTracking();
        State = NavigationState.ChooseDestination;
    }

    void HandleAlignmentReset()
    {
        startId = null;
        HideRoute();
        State = NavigationState.NotPlaced;
    }

    void Update()
    {
        if (State == NavigationState.NotPlaced || map == null || aligner == null)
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
            HideRoute();
            State = NavigationState.ChooseDestination;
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
            HideRoute();
            State = NavigationState.ChooseDestination;
            return;
        }

        Redraw(viewer);
    }

    void Redraw(Vector3 viewer)
    {
        lastDrawnViewer = viewer;
        BuildRoute(viewer);

        if (visualizer != null)
            visualizer.ShowPath(route);
        if (chevrons != null)
            chevrons.Show(route);

        RemainingMeters = PolylineLength(route);
        State = NavigationState.Navigating;
        RouteChanged?.Invoke();
    }

    // The drawn route starts at the viewer and drops the first node once the viewer has walked past it.
    void BuildRoute(Vector3 viewer)
    {
        route.Clear();
        route.Add(viewer);

        int first = 0;
        if (nodePath.Count > 1 && Vector3.Dot(viewer - nodePath[0], nodePath[1] - nodePath[0]) > 0f)
            first = 1;

        for (int i = first; i < nodePath.Count; i++)
            route.Add(nodePath[i]);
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
