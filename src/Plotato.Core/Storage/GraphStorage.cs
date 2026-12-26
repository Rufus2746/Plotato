using System.Numerics;
using System.Text.Json;
using Plotato.Core.Graphs;

namespace Plotato.Core.Storage;

public static class GraphStorage
{
    private readonly record struct PointDto(float X, float Y);
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    public static void Save(
        string filePath,
        IEnumerable<PointGraph> pointGraphs,
        IEnumerable<FunctionGraph> functionGraphs)
    {
        var dto = new ProjectDto
        {
            PointGraphs = pointGraphs.Select(g => new PointGraphDto
            {
                Name = g.Name,
                Color = [g.Color.X, g.Color.Y, g.Color.Z, g.Color.W],
                IsVisible = g.IsVisible,
                UseSpline = g.UseSpline,
                ShowPolyline = g.ShowPolyline,
                SplineColor = [g.SplineColor.X, g.SplineColor.Y, g.SplineColor.Z, g.SplineColor.W],
                Points = g.Points.Select(p => new PointDto(p.X, p.Y)).ToList()
            }).ToList(),
            FunctionGraphs = functionGraphs.Select(f => new FunctionGraphDto
            {
                Expression = f.ExpressionText,
                Color = [f.Color.X, f.Color.Y, f.Color.Z, f.Color.W],
                IsVisible = f.IsVisible
            }).ToList()
        };

        string json = JsonSerializer.Serialize(dto, JsonOptions);
        File.WriteAllText(filePath, json);
    }

    public static (List<PointGraph> PointGraphs, List<FunctionGraph> FunctionGraphs) Load(string filePath)
    {
        string json = File.ReadAllText(filePath);
        var dto = JsonSerializer.Deserialize<ProjectDto>(json, JsonOptions)
            ?? throw new InvalidDataException("Файл JSON пуст или имеет неверный формат.");

        var pointGraphs = new List<PointGraph>();
        foreach (var pg in dto.PointGraphs)
        {
            var graph = new PointGraph(
                pg.Name,
                ToVector4(pg.Color, new Vector4(0.18f, 0.44f, 0.70f, 1f)),
                pg.Points.Select(p => new Vector2(p.X, p.Y)))
            {
                IsVisible = pg.IsVisible,
                ShowPolyline = pg.ShowPolyline,
                UseSpline = pg.UseSpline,
                SplineColor = ToVector4(pg.SplineColor, new Vector4(0.90f, 0.45f, 0.10f, 1f)) // <-- и сюда
            };
            pointGraphs.Add(graph);
        }

        var functionGraphs = new List<FunctionGraph>();
        foreach (var fg in dto.FunctionGraphs)
        {
            var fn = new FunctionGraph(
                fg.Expression,
                ToVector4(fg.Color, new Vector4(0.22f, 0.55f, 0.27f, 1f)))
            {
                IsVisible = fg.IsVisible
            };
            functionGraphs.Add(fn);
        }

        return (pointGraphs, functionGraphs);
    }

    private static Vector4 ToVector4(float[]? c, Vector4 fallback) =>
        c is { Length: 4 } ? new Vector4(c[0], c[1], c[2], c[3]) : fallback;

    private sealed class ProjectDto
    {
        public List<PointGraphDto> PointGraphs { get; set; } = new();
        public List<FunctionGraphDto> FunctionGraphs { get; set; } = new();
    }

    private sealed class PointGraphDto
    {
        public string Name { get; set; } = "График";
        public float[] Color { get; set; } = [0.18f, 0.44f, 0.70f, 1f];
        public bool IsVisible { get; set; } = true;
        public bool UseSpline { get; set; }
        public List<PointDto> Points { get; set; } = new();
        public bool ShowPolyline { get; set; } = true;
        public float[]? SplineColor { get; set; }
    }

    private sealed class FunctionGraphDto
    {
        public string Expression { get; set; } = "";
        public float[] Color { get; set; } = [0.22f, 0.55f, 0.27f, 1f];
        public bool IsVisible { get; set; } = true;
    }
}