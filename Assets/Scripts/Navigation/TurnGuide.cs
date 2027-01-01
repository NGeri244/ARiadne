using System.Collections.Generic;
using UnityEngine;

public enum TurnKind
{
    Straight,
    Left,
    Right,
    Around
}

public static class TurnGuide
{
    const float MinTurnDegrees = 30f;
    const float AroundDegrees = 135f;

    // Finds the first real corner after the start index. The approach is the walking direction into the first point.
    public static TurnKind Find(IReadOnlyList<Vector3> route, int start, Vector3 approach, out int corner, out float meters)
    {
        corner = route.Count - 1;
        meters = 0f;

        for (int i = start + 1; i < route.Count; i++)
        {
            Vector3 incoming = route[i] - route[i - 1];
            meters += incoming.magnitude;
            if (i + 1 >= route.Count)
                break;

            if (i == start + 1 && approach.sqrMagnitude > 0f)
                incoming = approach;

            TurnKind kind = Classify(incoming, route[i + 1] - route[i]);
            if (kind != TurnKind.Straight)
            {
                corner = i;
                return kind;
            }
        }

        return TurnKind.Straight;
    }

    public static TurnKind Classify(Vector3 from, Vector3 to)
    {
        float angle = Vector3.SignedAngle(from, to, Vector3.up);
        float size = Mathf.Abs(angle);
        if (size < MinTurnDegrees)
            return TurnKind.Straight;
        if (size > AroundDegrees)
            return TurnKind.Around;
        return angle > 0f ? TurnKind.Right : TurnKind.Left;
    }
}
