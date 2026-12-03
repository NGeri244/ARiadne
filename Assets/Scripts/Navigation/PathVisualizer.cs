using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;

public class PathVisualizer : MonoBehaviour
{
    public const int Capacity = 32;
    const int StepsPerSegment = 4;
    const int SmoothCapacity = (Capacity - 1) * StepsPerSegment + 1;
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
        Hide();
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

        float length = 0f;
        for (int i = 0; i < count; i++)
        {
            Vector3 world = graphSpace.TransformPoint(localPoints[i]);
            world.y += FloorLiftMeters;
            positions[i] = world;
            if (i > 0)
                length += Vector3.Distance(positions[i - 1], world);
        }

        int smoothCount = WriteSmooth(count);
        var span = smooth.GetSubArray(0, smoothCount);
        ApplyLine(line, span);
        ApplyLine(halo, span);

        Vector2 scale = new Vector2(Mathf.Max(1f, length / RepeatMeters), 1f);
        line.textureScale = scale;
        if (halo != null)
            halo.textureScale = scale;
    }

    public void Hide()
    {
        HideLine(line);
        HideLine(halo);
    }

    int WriteSmooth(int count)
    {
        int written = 0;
        int segments = count - 1;
        for (int segment = 0; segment < segments; segment++)
        {
            Vector3 p0 = positions[segment == 0 ? 0 : segment - 1];
            Vector3 p1 = positions[segment];
            Vector3 p2 = positions[segment + 1];
            Vector3 p3 = positions[segment + 2 < count ? segment + 2 : count - 1];

            for (int step = 0; step < StepsPerSegment; step++)
            {
                if (written >= smooth.Length - 1)
                    break;

                float t = step / (float)StepsPerSegment;
                smooth[written] = Catmull(p0, p1, p2, p3, t);
                written++;
            }
        }

        smooth[written] = positions[count - 1];
        written++;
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

    static Vector3 Catmull(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
    {
        float t2 = t * t;
        float t3 = t2 * t;
        return 0.5f * (
            (2f * p1) +
            (-p0 + p2) * t +
            (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 +
            (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
    }
}
