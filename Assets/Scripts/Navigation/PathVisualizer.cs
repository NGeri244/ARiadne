using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;

public class PathVisualizer : MonoBehaviour
{
    public const int Capacity = 32;
    const int CornerSteps = 6;
    const int SmoothCapacity = Capacity * (CornerSteps + 1);
    const float CornerRadius = 0.5f;
    const float FloorLiftMeters = 0.015f;
    const float RepeatMeters = 0.45f;

    [SerializeField] LineRenderer line;
    [SerializeField] LineRenderer halo;
    [SerializeField] Transform graphSpace;
    [SerializeField] GraphAligner aligner;

    NativeArray<Vector3> positions;
    NativeArray<Vector3> smooth;

    public bool Suppressed { get; private set; }

    public void SetSuppressed(bool value)
    {
        Suppressed = value;
        if (value)
            Hide();
    }

    void Awake()
    {
        if (line == null)
            line = GetComponent<LineRenderer>();

        positions = new NativeArray<Vector3>(Capacity, Allocator.Persistent, NativeArrayOptions.ClearMemory);
        smooth = new NativeArray<Vector3>(SmoothCapacity, Allocator.Persistent, NativeArrayOptions.ClearMemory);
        SetRepeat(line);
        SetRepeat(halo);
        Hide();
    }

    // The renderers tile per meter, so the scale is the number of stripes in one meter.
    static void SetRepeat(LineRenderer renderer)
    {
        if (renderer != null)
            renderer.textureScale = new Vector2(1f / RepeatMeters, 1f);
    }

    void OnDestroy()
    {
        if (positions.IsCreated)
            positions.Dispose();
        if (smooth.IsCreated)
            smooth.Dispose();
    }

    public void ShowPath(IReadOnlyList<Vector3> localPoints)
    {
        if (Suppressed || line == null || graphSpace == null || aligner == null || !aligner.IsAligned
            || localPoints == null || localPoints.Count < 2)
        {
            Hide();
            return;
        }

        int count = localPoints.Count;
        if (count > positions.Length)
            count = positions.Length;

        for (int i = 0; i < count; i++)
        {
            Vector3 world = graphSpace.TransformPoint(localPoints[i]);
            world.y += FloorLiftMeters;
            positions[i] = world;
        }

        int smoothCount = WriteSmooth(count);
        var span = smooth.GetSubArray(0, smoothCount);
        ApplyLine(line, span);
        ApplyLine(halo, span);
    }

    public void Hide()
    {
        HideLine(line);
        HideLine(halo);
    }

    // Keeps the straight parts straight and rounds only the corners, so the line never swings out of the corridor.
    int WriteSmooth(int count)
    {
        int written = 0;
        smooth[written++] = positions[0];

        for (int i = 1; i < count - 1; i++)
        {
            Vector3 corner = positions[i];
            Vector3 before = positions[i - 1] - corner;
            Vector3 after = positions[i + 1] - corner;
            float cut = Mathf.Min(CornerRadius, Mathf.Min(before.magnitude, after.magnitude) * 0.5f);
            Vector3 enter = corner + before.normalized * cut;
            Vector3 leave = corner + after.normalized * cut;

            for (int step = 0; step <= CornerSteps; step++)
            {
                float t = step / (float)CornerSteps;
                smooth[written++] = Vector3.Lerp(Vector3.Lerp(enter, corner, t), Vector3.Lerp(corner, leave, t), t);
            }
        }

        smooth[written++] = positions[count - 1];
        return written;
    }

    static void ApplyLine(LineRenderer renderer, NativeArray<Vector3> span)
    {
        if (renderer == null)
            return;

        renderer.positionCount = span.Length;
        renderer.SetPositions(span);
        renderer.enabled = true;
    }

    static void HideLine(LineRenderer renderer)
    {
        if (renderer == null)
            return;

        renderer.positionCount = 0;
        renderer.enabled = false;
    }
}
