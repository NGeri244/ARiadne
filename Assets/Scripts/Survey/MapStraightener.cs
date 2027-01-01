using System.Collections.Generic;
using UnityEngine;

// Corrects the direction of a map whose starting wall was only aimed at by eye.
// Corridors nearly always run parallel or at right angles to the walls, so their common direction shows the real one.
public static class MapStraightener
{
    const float MinTotalMeters = 5f;
    const float MinAgreement = 0.7f;
    const float MaxTurnDegrees = 20f;

    // Gives the turn that makes the corridors line up with the wall. Fails when they do not point to one clear direction.
    public static bool TryFindTurn(List<GraphPoint> points, List<GraphLink> links, out float degrees)
    {
        degrees = 0f;
        var byId = new Dictionary<string, GraphPoint>();
        for (int i = 0; i < points.Count; i++)
            byId[points[i].id] = points[i];

        // Multiplying the angle by four makes all directions of a right-angled building fall together.
        // Long stretches count more, because a small sidestep hardly changes their direction.
        float sine = 0f;
        float cosine = 0f;
        float weight = 0f;
        float meters = 0f;
        for (int i = 0; i < links.Count; i++)
        {
            if (!byId.TryGetValue(links[i].a, out GraphPoint a) || !byId.TryGetValue(links[i].b, out GraphPoint b))
                continue;

            float x = b.x - a.x;
            float z = b.z - a.z;
            float squared = x * x + z * z;
            float angle = Mathf.Atan2(x, z) * 4f;
            sine += Mathf.Sin(angle) * squared;
            cosine += Mathf.Cos(angle) * squared;
            weight += squared;
            meters += Mathf.Sqrt(squared);
        }

        if (meters < MinTotalMeters || Mathf.Sqrt(sine * sine + cosine * cosine) < weight * MinAgreement)
            return false;

        degrees = -Mathf.Atan2(sine, cosine) * 0.25f * Mathf.Rad2Deg;
        return Mathf.Abs(degrees) <= MaxTurnDegrees;
    }

    public static void Turn(List<GraphPoint> points, float degrees)
    {
        float sine = Mathf.Sin(degrees * Mathf.Deg2Rad);
        float cosine = Mathf.Cos(degrees * Mathf.Deg2Rad);
        for (int i = 0; i < points.Count; i++)
        {
            float x = points[i].x;
            float z = points[i].z;
            points[i].x = x * cosine + z * sine;
            points[i].z = z * cosine - x * sine;
        }
    }
}
