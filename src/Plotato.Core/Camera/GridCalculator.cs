namespace Plotato.Core.Camera;

public static class GridCalculator
{
    /// <summary>
    /// Вычисляет «красивый» шаг основной сетки (1, 2 или 5 * 10^n),
    /// чтобы линии находились примерно на расстоянии targetPixelSpacing пикселей друг от друга.
    /// </summary>
    public static float CalculateMajorStep(float pixelsPerUnit, float targetPixelSpacing = 90f)
    {
        float rawStep = targetPixelSpacing / pixelsPerUnit;
        float exponent = MathF.Floor(MathF.Log10(rawStep));
        float magnitude = MathF.Pow(10f, exponent);
        float normalized = rawStep / magnitude;

        float niceFactor = normalized switch
        {
            < 1.5f => 1f,
            < 3.5f => 2f,
            < 7.5f => 5f,
            _ => 10f
        };

        return niceFactor * magnitude;
    }

    /// <summary>Форматирует число для подписи на оси без артефактов вроде "-0".</summary>
    public static string FormatLabel(float value)
    {
        if (MathF.Abs(value) < 1e-6f)
            return "0";

        if (MathF.Abs(value) >= 1e5f || MathF.Abs(value) < 1e-3f)
            return value.ToString("0.##E+0");

        return value.ToString("0.####");
    }
}