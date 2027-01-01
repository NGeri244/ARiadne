using System;
using UnityEngine;

public class GraphAligner : MonoBehaviour
{
    const float WallDistanceMeters = 0.6f;
    const float EyeHeightMeters = 1.4f;

    [SerializeField] Transform graphSpace;
    [SerializeField] Transform viewCamera;

    public bool IsAligned { get; private set; }

    public event Action Aligned;

    public event Action AlignmentReset;

    Transform placement;

    // The graph starts at the starting wall and its z axis points away from that wall, into the building.
    // Here the wall is only known by eye: the user stands one step in front of it and looks at it.
    public void AlignAtWall()
    {
        if (viewCamera == null)
            return;

        Vector3 forward = viewCamera.forward;
        forward.y = 0f;
        if (forward.sqrMagnitude < 0.0001f)
            forward = Vector3.forward;
        else
            forward.Normalize();

        Place(viewCamera.position + forward * WallDistanceMeters, -forward);
    }

    // The printed code hangs at the start of the graph, so its measured place gives the place of the whole graph.
    public void AlignToCode(CodePoseResult code)
    {
        if (viewCamera != null)
            Place(code.center, code.normal);
    }

    // Turns the graph back by the angle its points were turned, so the path stays where it was in the room.
    public void CompensateTurn(float degrees)
    {
        if (graphSpace != null)
            graphSpace.localRotation *= Quaternion.AngleAxis(-degrees, Vector3.up);
    }

    void Place(Vector3 position, Vector3 direction)
    {
        if (IsAligned || graphSpace == null)
            return;

        position.y = viewCamera.position.y - EyeHeightMeters;
        var holder = new GameObject("GraphPlacement");
        holder.transform.SetPositionAndRotation(position, Quaternion.LookRotation(direction, Vector3.up));
        placement = holder.transform;

        graphSpace.SetParent(placement, false);
        graphSpace.localPosition = Vector3.zero;
        graphSpace.localRotation = Quaternion.identity;
        graphSpace.localScale = Vector3.one;
        IsAligned = true;
        Aligned?.Invoke();
    }

    // Camera position in graph space, flattened onto the graph floor.
    public bool TryGetViewerPosition(out Vector3 graphPosition)
    {
        if (!IsAligned || graphSpace == null || viewCamera == null)
        {
            graphPosition = default;
            return false;
        }

        graphPosition = graphSpace.InverseTransformPoint(viewCamera.position);
        graphPosition.y = 0f;
        return true;
    }

    // Direction the camera faces in graph space, flattened onto the graph floor.
    public bool TryGetViewerHeading(out Vector3 heading)
    {
        heading = default;
        if (!IsAligned || graphSpace == null || viewCamera == null)
            return false;

        // Looking almost straight down leaves no usable forward direction, so the top of the phone is used instead.
        Vector3 forward = viewCamera.forward;
        if (Mathf.Abs(forward.y) > 0.95f)
            forward = forward.y < 0f ? viewCamera.up : -viewCamera.up;

        heading = graphSpace.InverseTransformDirection(forward);
        heading.y = 0f;
        if (heading.sqrMagnitude < 0.0001f)
            return false;

        heading.Normalize();
        return true;
    }

    public void ResetAlignment()
    {
        IsAligned = false;

        if (graphSpace != null)
        {
            graphSpace.SetParent(null, false);
            graphSpace.localPosition = Vector3.zero;
            graphSpace.localRotation = Quaternion.identity;
            graphSpace.localScale = Vector3.one;
        }

        if (placement != null)
        {
            Destroy(placement.gameObject);
            placement = null;
        }

        AlignmentReset?.Invoke();
    }
}
