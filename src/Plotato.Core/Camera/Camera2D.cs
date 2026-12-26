using System.Numerics;

namespace Plotato.Core.Camera;

public class Camera2D
{
    /// <summary>Координаты центра экрана в мировом пространстве.</summary>
    public Vector2 Position { get; set; } = Vector2.Zero;

    /// <summary>Масштаб: сколько пикселей приходится на 1 единицу графика.</summary>
    public const float DefaultPixelsPerUnit = 60f;

    public float MinZoom { get; set; } = 1e-4f;
    public float MaxZoom { get; set; } = 1e6f;

    public float PixelsPerUnit { get; private set; } = DefaultPixelsPerUnit;

    public void Reset()
    {
        Position = Vector2.Zero;
        PixelsPerUnit = DefaultPixelsPerUnit;
    }

    /// <summary>Перевод экранных координат (пиксели) в мировые (график).</summary>
    public Vector2 ScreenToWorld(Vector2 screenPos, Vector2 viewportSize)
    {
        float worldX = Position.X + (screenPos.X - viewportSize.X * 0.5f) / PixelsPerUnit;
        float worldY = Position.Y - (screenPos.Y - viewportSize.Y * 0.5f) / PixelsPerUnit;
        return new Vector2(worldX, worldY);
    }

    /// <summary>Перевод мировых координат (график) в экранные (пиксели).</summary>
    public Vector2 WorldToScreen(Vector2 worldPos, Vector2 viewportSize)
    {
        float screenX = (worldPos.X - Position.X) * PixelsPerUnit + viewportSize.X * 0.5f;
        float screenY = (Position.Y - worldPos.Y) * PixelsPerUnit + viewportSize.Y * 0.5f;
        return new Vector2(screenX, screenY);
    }

    /// <summary>Панорамирование (перетаскивание графика мышью).</summary>
    public void Pan(Vector2 screenDelta)
    {
        Position = new Vector2(
            Position.X - screenDelta.X / PixelsPerUnit,
            Position.Y + screenDelta.Y / PixelsPerUnit
        );
    }

    /// <summary>Масштабирование с сохранением точки под курсором на месте.</summary>
    public void ZoomAt(Vector2 mouseScreenPos, Vector2 viewportSize, float zoomFactor)
    {
        Vector2 worldBefore = ScreenToWorld(mouseScreenPos, viewportSize);

        PixelsPerUnit = Math.Clamp(PixelsPerUnit * zoomFactor, MinZoom, MaxZoom);

        Vector2 worldAfter = ScreenToWorld(mouseScreenPos, viewportSize);
        Position += worldBefore - worldAfter;
    }

    /// <summary>Видимые границы графика в мировых координатах (MinX, MinY, MaxX, MaxY).</summary>
    public (float MinX, float MinY, float MaxX, float MaxY) GetVisibleBounds(Vector2 viewportSize)
    {
        Vector2 topLeft = ScreenToWorld(Vector2.Zero, viewportSize);
        Vector2 bottomRight = ScreenToWorld(viewportSize, viewportSize);
        return (topLeft.X, bottomRight.Y, bottomRight.X, topLeft.Y);
    }
}