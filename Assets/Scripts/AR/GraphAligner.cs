using System;
using UnityEngine;

public class GraphAligner : MonoBehaviour
{
    const float PlaceAheadMeters = 1.2f;
    const float EyeHeightMeters = 1.4f;

    [SerializeField] Transform graphSpace;
    [SerializeField] Transform viewCamera;

    public bool IsAligned { get; private set; }

    public event Action Aligned;

    public event Action AlignmentReset;

    Transform placement;

    public void AlignInFrontOfCamera()
    {
        if (IsAligned || graphSpace == null)
            return;

        if (viewCamera == null && Camera.main != null)
            viewCamera = Camera.main.transform;

        if (viewCamera == null)
            return;

        Vector3 forward = viewCamera.forward;
        forward.y = 0f;
        if (forward.sqrMagnitude < 0.0001f)
            forward = Vector3.forward;
        else
            forward.Normalize();

        Vector3 position = viewCamera.position + forward * PlaceAheadMeters;
        position.y -= EyeHeightMeters;

        var holder = new GameObject("GraphPlacement");
        holder.transform.SetPositionAndRotation(position, Quaternion.LookRotation(forward, Vector3.up));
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
