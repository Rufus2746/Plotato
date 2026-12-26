using System.Numerics;

namespace Plotato.Core.Graphs;

public class PointGraph
{
    public string Name { get; set; } = "График по точкам";
    public Vector4 Color { get; set; } = new(0.18f, 0.44f, 0.70f, 1.0f); // Синий в стиле Desmos
    public bool IsVisible { get; set; } = true;
    public List<Vector2> Points { get; } = new();

    public PointGraph() { }

    public PointGraph(string name, Vector4 color, IEnumerable<Vector2> initialPoints)
    {
        Name = name;
        Color = color;
        Points.AddRange(initialPoints);
    }

    public bool ShowPolyline { get; set; } = true;
    public bool UseSpline { get; set; } = false;
    public Vector4 SplineColor { get; set; } = new(0.90f, 0.45f, 0.10f, 1.0f);
}