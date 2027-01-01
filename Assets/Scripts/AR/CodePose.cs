using System;
using System.Collections.Generic;
using UnityEngine;

// One camera frame in which the code was visible.
public struct CodeView
{
    // Image positions of the three big corner patterns and of the small alignment pattern.
    public Vector2 topLeft;
    public Vector2 topRight;
    public Vector2 bottomLeft;
    public Vector2 alignment;

    // Number of modules along one side of the code.
    public int modules;

    public Vector2 focalLength;
    public Vector2 principalPoint;

    public Vector3 position;
    public Vector3 right;
    public Vector3 up;
    public Vector3 forward;
}

public struct CodePoseResult
{
    public Vector3 center;

    // Horizontal direction that points away from the wall, toward the reader.
    public Vector3 normal;

    // Expected error of the direction, in degrees.
    public float uncertainty;

    // Average distance between the measured and the calculated corner positions, in pixels.
    public float error;
}

// Finds where a printed code of a known size hangs. The code is assumed to hang upright on a vertical wall.
public static class CodePose
{
    const int Unknowns = 5;
    const int Corners = 4;
    const int Residuals = Corners * 2;
    const int Iterations = 25;
    const double MaxRoll = 0.45;
    const double MinPixelNoise = 0.5;
    const double StartYaw = 0.35;
    const float MinOutlierDegrees = 1f;

    // The camera image can be rotated by quarter turns relative to the screen. The right turn is the one that fits.
    public static bool TrySolve(CodeView view, float size, out CodePoseResult result)
    {
        result = default;
        if (size <= 0f || view.modules <= 7)
            return false;

        double[] best = null;
        double bestCost = double.MaxValue;
        int bestTurn = 0;

        for (int turn = 0; turn < 4; turn++)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                double[] guess = Guess(view, size, turn, side * StartYaw);
                double cost = Refine(view, size, turn, guess);
                if (Math.Abs(guess[4]) < MaxRoll && cost < bestCost)
                {
                    best = guess;
                    bestCost = cost;
                    bestTurn = turn;
                }
            }
        }

        if (best == null)
            return false;

        double noise = Math.Max(MinPixelNoise, Math.Sqrt(bestCost / (Residuals - Unknowns)));
        var normal = new double[Unknowns, Unknowns];
        Linearize(view, size, bestTurn, best, normal, new double[Unknowns]);
        double variance = InverseDiagonal(normal, 3);

        result.center = new Vector3((float)best[0], (float)best[1], (float)best[2]);
        result.normal = new Vector3((float)Math.Sin(best[3]), 0f, (float)Math.Cos(best[3]));
        result.uncertainty = (float)(noise * Math.Sqrt(Math.Max(0.0, variance)) * 180.0 / Math.PI);
        result.error = (float)Math.Sqrt(bestCost / Residuals);
        return !double.IsNaN(bestCost);
    }

    // Averages several measurements and leaves out the ones that disagree with the rest.
    public static CodePoseResult Combine(List<CodePoseResult> results)
    {
        int count = results.Count;
        var angles = new float[count];
        for (int i = 0; i < count; i++)
            angles[i] = Vector3.SignedAngle(results[0].normal, results[i].normal, Vector3.up);

        float middle = Median(angles);
        var distances = new float[count];
        for (int i = 0; i < count; i++)
            distances[i] = Mathf.Abs(angles[i] - middle);
        float limit = Mathf.Max(MinOutlierDegrees, Median(distances) * 3f);

        Vector3 center = Vector3.zero;
        float angle = 0f;
        float claimed = 0f;
        float error = 0f;
        int used = 0;
        for (int i = 0; i < count; i++)
        {
            if (Mathf.Abs(angles[i] - middle) > limit)
                continue;

            center += results[i].center;
            angle += angles[i];
            claimed += results[i].uncertainty;
            error += results[i].error;
            used++;
        }

        angle /= used;
        float spread = 0f;
        for (int i = 0; i < count; i++)
        {
            if (Mathf.Abs(angles[i] - middle) <= limit)
                spread += (angles[i] - angle) * (angles[i] - angle);
        }

        float deviation = Mathf.Max(claimed / used, Mathf.Sqrt(spread / used));
        return new CodePoseResult
        {
            center = center / used,
            normal = Quaternion.AngleAxis(angle, Vector3.up) * results[0].normal,
            uncertainty = deviation / Mathf.Sqrt(used),
            error = error / used
        };
    }

    static float Median(float[] values)
    {
        var sorted = (float[])values.Clone();
        Array.Sort(sorted);
        return sorted[sorted.Length / 2];
    }

    // Starting point for the fit: the code faces the reader, turned a little to one side.
    static double[] Guess(CodeView view, float size, int turn, double yaw)
    {
        Vector2 middle = (view.topRight + view.bottomLeft) * 0.5f;
        float span = Mathf.Max((view.topRight - view.topLeft).magnitude, (view.bottomLeft - view.topLeft).magnitude);
        float between = size * (1f - 7f / view.modules);
        float depth = view.focalLength.x * between / Mathf.Max(1f, span);

        float u = (middle.x - view.principalPoint.x) / view.focalLength.x;
        float v = (middle.y - view.principalPoint.y) / view.focalLength.y;
        float x = u;
        float y = v;
        if (turn == 1)
        {
            x = -v;
            y = u;
        }
        else if (turn == 2)
        {
            x = -u;
            y = -v;
        }
        else if (turn == 3)
        {
            x = v;
            y = -u;
        }

        Vector3 center = view.position + (view.forward + view.right * x - view.up * y) * depth;
        double facing = Math.Atan2(view.position.x - center.x, view.position.z - center.z);
        return new[] { center.x, center.y, center.z, facing + yaw, 0.0 };
    }

    // Levenberg-Marquardt: small careful steps toward the pose with the smallest error.
    static double Refine(CodeView view, float size, int turn, double[] pose)
    {
        var normal = new double[Unknowns, Unknowns];
        var gradient = new double[Unknowns];
        var trial = new double[Unknowns];
        double damping = 1e-3;
        double cost = Linearize(view, size, turn, pose, normal, gradient);

        for (int i = 0; i < Iterations; i++)
        {
            double[] step = Solve(normal, gradient, damping);
            if (step == null)
                break;

            for (int k = 0; k < Unknowns; k++)
                trial[k] = pose[k] - step[k];

            double next = Cost(view, size, turn, trial);
            if (next < cost)
            {
                bool settled = cost - next < 1e-9 * cost;
                Array.Copy(trial, pose, Unknowns);
                cost = Linearize(view, size, turn, pose, normal, gradient);
                damping = Math.Max(1e-9, damping * 0.3);
                if (settled)
                    break;
            }
            else
            {
                damping *= 8.0;
                if (damping > 1e9)
                    break;
            }
        }

        return cost;
    }

    static double Linearize(CodeView view, float size, int turn, double[] pose, double[,] normal, double[] gradient)
    {
        Array.Clear(normal, 0, normal.Length);
        Array.Clear(gradient, 0, gradient.Length);
        var slopeU = new double[Unknowns];
        var slopeV = new double[Unknowns];
        var moved = new double[Unknowns];
        double cost = 0.0;

        for (int c = 0; c < Corners; c++)
        {
            Project(view, size, turn, c, pose, out double u, out double v);
            Vector2 seen = Corner(view, c);
            double du = u - seen.x;
            double dv = v - seen.y;
            cost += du * du + dv * dv;

            for (int k = 0; k < Unknowns; k++)
            {
                const double Delta = 1e-5;
                Array.Copy(pose, moved, Unknowns);
                moved[k] += Delta;
                Project(view, size, turn, c, moved, out double mu, out double mv);
                slopeU[k] = (mu - u) / Delta;
                slopeV[k] = (mv - v) / Delta;
            }

            for (int a = 0; a < Unknowns; a++)
            {
                gradient[a] += slopeU[a] * du + slopeV[a] * dv;
                for (int b = 0; b < Unknowns; b++)
                    normal[a, b] += slopeU[a] * slopeU[b] + slopeV[a] * slopeV[b];
            }
        }

        return cost;
    }

    static double Cost(CodeView view, float size, int turn, double[] pose)
    {
        double cost = 0.0;
        for (int c = 0; c < Corners; c++)
        {
            Project(view, size, turn, c, pose, out double u, out double v);
            Vector2 seen = Corner(view, c);
            cost += (u - seen.x) * (u - seen.x) + (v - seen.y) * (v - seen.y);
        }

        return cost;
    }

    // Calculates where a corner would appear in the camera image if the code hung at the given pose.
    static void Project(CodeView view, float size, int turn, int corner, double[] pose, out double u, out double v)
    {
        double finder = size * (0.5 - 3.5 / view.modules);
        double align = size * (0.5 - 6.5 / view.modules);
        double across = corner == 0 || corner == 2 ? -finder : corner == 1 ? finder : align;
        double above = corner == 0 || corner == 1 ? finder : corner == 2 ? -finder : -align;

        // A crooked page turns around its center.
        double cosRoll = Math.Cos(pose[4]);
        double sinRoll = Math.Sin(pose[4]);
        double x = across * cosRoll - above * sinRoll;
        double y = across * sinRoll + above * cosRoll;

        // For the reader, right on the page is up x (-normal).
        double dx = pose[0] - x * Math.Cos(pose[3]) - view.position.x;
        double dy = pose[1] + y - view.position.y;
        double dz = pose[2] + x * Math.Sin(pose[3]) - view.position.z;

        double depth = Math.Max(0.01, dx * view.forward.x + dy * view.forward.y + dz * view.forward.z);
        double side = (dx * view.right.x + dy * view.right.y + dz * view.right.z) / depth;
        double down = -(dx * view.up.x + dy * view.up.y + dz * view.up.z) / depth;

        double a = side;
        double b = down;
        if (turn == 1)
        {
            a = down;
            b = -side;
        }
        else if (turn == 2)
        {
            a = -side;
            b = -down;
        }
        else if (turn == 3)
        {
            a = -down;
            b = side;
        }

        u = view.principalPoint.x + view.focalLength.x * a;
        v = view.principalPoint.y + view.focalLength.y * b;
    }

    static Vector2 Corner(CodeView view, int index)
    {
        switch (index)
        {
            case 0:
                return view.topLeft;
            case 1:
                return view.topRight;
            case 2:
                return view.bottomLeft;
            default:
                return view.alignment;
        }
    }

    static double InverseDiagonal(double[,] matrix, int index)
    {
        var unit = new double[Unknowns];
        unit[index] = 1.0;
        double[] column = Solve(matrix, unit, 0.0);
        return column != null ? column[index] : double.MaxValue;
    }

    static double[] Solve(double[,] matrix, double[] right, double damping)
    {
        var a = (double[,])matrix.Clone();
        var x = (double[])right.Clone();
        for (int i = 0; i < Unknowns; i++)
            a[i, i] *= 1.0 + damping;

        for (int i = 0; i < Unknowns; i++)
        {
            int pivot = i;
            for (int r = i + 1; r < Unknowns; r++)
            {
                if (Math.Abs(a[r, i]) > Math.Abs(a[pivot, i]))
                    pivot = r;
            }

            if (Math.Abs(a[pivot, i]) < 1e-12)
                return null;

            if (pivot != i)
            {
                for (int c = 0; c < Unknowns; c++)
                {
                    double swap = a[i, c];
                    a[i, c] = a[pivot, c];
                    a[pivot, c] = swap;
                }

                double other = x[i];
                x[i] = x[pivot];
                x[pivot] = other;
            }

            for (int r = 0; r < Unknowns; r++)
            {
                if (r == i)
                    continue;

                double factor = a[r, i] / a[i, i];
                for (int c = i; c < Unknowns; c++)
                    a[r, c] -= factor * a[i, c];
                x[r] -= factor * x[i];
            }
        }

        for (int i = 0; i < Unknowns; i++)
            x[i] /= a[i, i];
        return x;
    }
}
