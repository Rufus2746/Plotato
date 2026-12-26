using OpenTK.Graphics.OpenGL4;
using Plotato.Core.Camera;
using Plotato.Rendering.Shaders;
using SysVec2 = System.Numerics.Vector2;
using SysVec4 = System.Numerics.Vector4;

namespace Plotato.Rendering.Renderers;

public class GridRenderer : IDisposable
{
    private readonly ShaderProgram _shader;
    private readonly int _vao;
    private readonly int _vbo;
    private readonly List<float> _vertices = new(2048);

    private static readonly SysVec4 MinorGridColor = new(0.90f, 0.90f, 0.90f, 1f);
    private static readonly SysVec4 MajorGridColor = new(0.75f, 0.75f, 0.75f, 1f);
    private static readonly SysVec4 AxisColor      = new(0.15f, 0.15f, 0.15f, 1f);

    public GridRenderer()
    {
        const string vertexSrc = """
            #version 330 core
            layout(location = 0) in vec2 aPos;

            uniform vec2 uCameraPos;
            uniform float uPixelsPerUnit;
            uniform vec2 uViewportSize;

            void main()
            {
                vec2 ndc = (aPos - uCameraPos) * uPixelsPerUnit / (uViewportSize * 0.5);
                gl_Position = vec4(ndc, 0.0, 1.0);
            }
            """;

        const string fragmentSrc = """
            #version 330 core
            uniform vec4 uColor;
            out vec4 FragColor;

            void main()
            {
                FragColor = uColor;
            }
            """;

        _shader = new ShaderProgram(vertexSrc, fragmentSrc);

        _vao = GL.GenVertexArray();
        _vbo = GL.GenBuffer();

        GL.BindVertexArray(_vao);
        GL.BindBuffer(BufferTarget.ArrayBuffer, _vbo);
        GL.EnableVertexAttribArray(0);
        GL.VertexAttribPointer(0, 2, VertexAttribPointerType.Float, false, 2 * sizeof(float), 0);
        GL.BindVertexArray(0);
    }

    public void Render(Camera2D camera, SysVec2 viewportSize)
    {
        var (minX, minY, maxX, maxY) = camera.GetVisibleBounds(viewportSize);
        float majorStep = GridCalculator.CalculateMajorStep(camera.PixelsPerUnit);
        float minorStep = majorStep / 5f;

        _shader.Use();
        _shader.SetVector2("uCameraPos", camera.Position);
        _shader.SetFloat("uPixelsPerUnit", camera.PixelsPerUnit);
        _shader.SetVector2("uViewportSize", viewportSize);

        GL.BindVertexArray(_vao);

        // 1. Мелкая сетка
        DrawGridLines(minX, minY, maxX, maxY, minorStep, MinorGridColor, 1.0f);

        // 2. Основная сетка
        DrawGridLines(minX, minY, maxX, maxY, majorStep, MajorGridColor, 1.2f);

        // 3. Главные оси X и Y
        _vertices.Clear();
        if (minY <= 0 && maxY >= 0) AddLine(minX, 0, maxX, 0);
        if (minX <= 0 && maxX >= 0) AddLine(0, minY, 0, maxY);
        FlushLines(AxisColor, 2.0f);

        GL.BindVertexArray(0);
    }

    private void DrawGridLines(float minX, float minY, float maxX, float maxY, float step, SysVec4 color, float width)
    {
        _vertices.Clear();

        float startX = MathF.Floor(minX / step) * step;
        for (float x = startX; x <= maxX; x += step)
            AddLine(x, minY, x, maxY);

        float startY = MathF.Floor(minY / step) * step;
        for (float y = startY; y <= maxY; y += step)
            AddLine(minX, y, maxX, y);

        FlushLines(color, width);
    }

    private void AddLine(float x1, float y1, float x2, float y2)
    {
        _vertices.Add(x1);
        _vertices.Add(y1);
        _vertices.Add(x2);
        _vertices.Add(y2);
    }

    private void FlushLines(SysVec4 color, float lineWidth)
    {
        if (_vertices.Count == 0) return;

        var data = _vertices.ToArray();
        GL.BindBuffer(BufferTarget.ArrayBuffer, _vbo);
        GL.BufferData(BufferTarget.ArrayBuffer, data.Length * sizeof(float), data, BufferUsageHint.StreamDraw);

        _shader.SetVector4("uColor", color);
        GL.LineWidth(lineWidth);
        GL.DrawArrays(PrimitiveType.Lines, 0, data.Length / 2);
    }

    public void Dispose()
    {
        _shader.Dispose();
        GL.DeleteBuffer(_vbo);
        GL.DeleteVertexArray(_vao);
    }
}