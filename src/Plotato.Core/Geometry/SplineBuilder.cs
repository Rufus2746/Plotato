using System.Numerics;

namespace Plotato.Core.Geometry;

public static class SplineBuilder
{
    /// <summary>
    /// Строит плавную кривую (центростремительный сплайн Catmull-Rom),
    /// проходящую строго через все заданные точки.
    /// </summary>
    public static List<Vector2> BuildCatmullRom(IReadOnlyList<Vector2> points, int segmentsPerSpan = 20)
    {
        if (points.Count < 3)
            return new List<Vector2>(points);

        var result = new List<Vector2>((points.Count - 1) * segmentsPerSpan + 1);

        for (int i = 0; i < points.Count - 1; i++)
        {
            // Для крайних сегментов отражаем соседнюю точку, чтобы задать плавную касательную
            Vector2 p0 = i == 0 ? points[0] + (points[0] - points[1]) : points[i - 1];
            Vector2 p1 = points[i];
            Vector2 p2 = points[i + 1];
            Vector2 p3 = i == points.Count - 2 ? points[^1] + (points[^1] - points[^2]) : points[i + 2];

            AppendSpan(result, p0, p1, p2, p3, segmentsPerSpan, includeLast: i == points.Count - 2);
        }

        return result;
    }

    private static void AppendSpan(
        List<Vector2> output,
        Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3,
        int segments,
        bool includeLast)
    {
        const float alpha = 0.5f; // 0.5 = центростремительный (без петель и выбросов)

        float t0 = 0f;
        float t1 = NextT(t0, p0, p1, alpha);
        float t2 = NextT(t1, p1, p2, alpha);
        float t3 = NextT(t2, p2, p3, alpha);

        int count = includeLast ? segments : segments - 1;
        for (int s = 0; s <= count; s++)
        {
            float t = t1 + (t2 - t1) * (s / (float)segments);

            Vector2 a1 = Lerp(p0, p1, t0, t1, t);
            Vector2 a2 = Lerp(p1, p2, t1, t2, t);
            Vector2 a3 = Lerp(p2, p3, t2, t3, t);

            Vector2 b1 = Lerp(a1, a2, t0, t2, t);
            Vector2 b2 = Lerp(a2, a3, t1, t3, t);

            Vector2 c = Lerp(b1, b2, t1, t2, t);
            output.Add(c);
        }
    }

    private static float NextT(float tPrev, Vector2 a, Vector2 b, float alpha)
    {
        float dist = Vector2.Distance(a, b);
        return tPrev + MathF.Pow(MathF.Max(dist, 1e-4f), alpha);
    }

    private static Vector2 Lerp(Vector2 a, Vector2 b, float tA, float tB, float t)
    {
        float denom = tB - tA;
        if (MathF.Abs(denom) < 1e-6f) return a;
        return ((tB - t) * a + (t - tA) * b) / denom;
    }
}