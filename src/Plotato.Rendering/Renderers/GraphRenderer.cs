using OpenTK.Graphics.OpenGL4;
using Plotato.Core.Camera;
using Plotato.Rendering.Shaders;
using SysVec2 = System.Numerics.Vector2;
using SysVec4 = System.Numerics.Vector4;

namespace Plotato.Rendering.Renderers;

public class GraphRenderer : IDisposable
{
    private readonly ShaderProgram _lineShader;
    private readonly ShaderProgram _pointShader;
    private readonly int _vao;
    private readonly int _vbo;

    public GraphRenderer()
    {
        const string vertexSrc = """
            #version 330 core
            layout(location = 0) in vec2 aPos;

            uniform vec2 uCameraPos;
            uniform float uPixelsPerUnit;
            uniform vec2 uViewportSize;
            uniform float uPointSize;

            void main()
            {
                vec2 ndc = (aPos - uCameraPos) * uPixelsPerUnit / (uViewportSize * 0.5);
                gl_Position = vec4(ndc, 0.0, 1.0);
                gl_PointSize = uPointSize;
            }
            """;

        const string lineFragmentSrc = """
            #version 330 core
            uniform vec4 uColor;
            out vec4 FragColor;

            void main()
            {
                FragColor = uColor;
            }
            """;

        const string pointFragmentSrc = """
            #version 330 core
            uniform vec4 uColor;
            out vec4 FragColor;

            void main()
            {
                vec2 coord = gl_PointCoord - vec2(0.5);
                if (length(coord) > 0.5)
                    discard;
                FragColor = uColor;
            }
            """;

        _lineShader = new ShaderProgram(vertexSrc, lineFragmentSrc);
        _pointShader = new ShaderProgram(vertexSrc, pointFragmentSrc);

        _vao = GL.GenVertexArray();
        _vbo = GL.GenBuffer();

        GL.BindVertexArray(_vao);
        GL.BindBuffer(BufferTarget.ArrayBuffer, _vbo);
        GL.EnableVertexAttribArray(0);
        GL.VertexAttribPointer(0, 2, VertexAttribPointerType.Float, false, 2 * sizeof(float), 0);
        GL.BindVertexArray(0);
    }

    public void RenderPolyline(IReadOnlyList<SysVec2> points, SysVec4 color, Camera2D camera, SysVec2 viewportSize, float lineWidth = 2.5f)
    {
        if (points.Count == 0) return;

        float[] data = new float[points.Count * 2];
        for (int i = 0; i < points.Count; i++)
        {
            data[i * 2] = points[i].X;
            data[i * 2 + 1] = points[i].Y;
        }

        GL.BindVertexArray(_vao);
        GL.BindBuffer(BufferTarget.ArrayBuffer, _vbo);
        GL.BufferData(BufferTarget.ArrayBuffer, data.Length * sizeof(float), data, BufferUsageHint.StreamDraw);

        // 1. Ломаная линия
        if (points.Count >= 2)
        {
            _lineShader.Use();
            _lineShader.SetVector2("uCameraPos", camera.Position);
            _lineShader.SetFloat("uPixelsPerUnit", camera.PixelsPerUnit);
            _lineShader.SetVector2("uViewportSize", viewportSize);
            _lineShader.SetFloat("uPointSize", 1f);
            _lineShader.SetVector4("uColor", color);

            GL.LineWidth(lineWidth);
            GL.DrawArrays(PrimitiveType.LineStrip, 0, points.Count);
        }

        // 2. Маркеры точек
        GL.Enable(EnableCap.ProgramPointSize);
        _pointShader.Use();
        _pointShader.SetVector2("uCameraPos", camera.Position);
        _pointShader.SetFloat("uPixelsPerUnit", camera.PixelsPerUnit);
        _pointShader.SetVector2("uViewportSize", viewportSize);
        _pointShader.SetFloat("uPointSize", 10f);
        _pointShader.SetVector4("uColor", color);

        GL.DrawArrays(PrimitiveType.Points, 0, points.Count);
        GL.Disable(EnableCap.ProgramPointSize);

        GL.BindVertexArray(0);
    }

    public void Dispose()
    {
        _lineShader.Dispose();
        _pointShader.Dispose();
        GL.DeleteBuffer(_vbo);
        GL.DeleteVertexArray(_vao);
    }

    public void RenderFunction(
        Func<double, double> func,
        SysVec4 color,
        Camera2D camera,
        SysVec2 viewportSize,
        float lineWidth = 2.5f)
    {
        var (minX, minY, maxX, maxY) = camera.GetVisibleBounds(viewportSize);
        float visibleHeight = maxY - minY;
        int samples = Math.Max(200, (int)(viewportSize.X / 2f));
        float stepX = (maxX - minX) / samples;

        _lineShader.Use();
        _lineShader.SetVector2("uCameraPos", camera.Position);
        _lineShader.SetFloat("uPixelsPerUnit", camera.PixelsPerUnit);
        _lineShader.SetVector2("uViewportSize", viewportSize);
        _lineShader.SetFloat("uPointSize", 1f);
        _lineShader.SetVector4("uColor", color);

        GL.BindVertexArray(_vao);
        GL.LineWidth(lineWidth);

        var segment = new List<float>(samples * 2);
        double? prevY = null;

        for (int i = 0; i <= samples; i++)
        {
            double x = minX + i * stepX;
            double y = func(x);

            bool isValid = !double.IsNaN(y) && !double.IsInfinity(y);
            bool isJump = isValid && prevY.HasValue && Math.Abs(y - prevY.Value) > visibleHeight * 2.0;

            if (!isValid || isJump)
            {
                FlushSegment(segment);
                prevY = isValid ? y : null;
                if (isValid)
                {
                    segment.Add((float)x);
                    segment.Add((float)y);
                }
                continue;
            }

            segment.Add((float)x);
            segment.Add((float)y);
            prevY = y;
        }

        FlushSegment(segment);
        GL.BindVertexArray(0);
    }

    private void FlushSegment(List<float> segment)
    {
        if (segment.Count >= 4) // Минимум 2 точки
        {
            var data = segment.ToArray();
            GL.BindBuffer(BufferTarget.ArrayBuffer, _vbo);
            GL.BufferData(BufferTarget.ArrayBuffer, data.Length * sizeof(float), data, BufferUsageHint.StreamDraw);
            GL.DrawArrays(PrimitiveType.LineStrip, 0, data.Length / 2);
        }
        segment.Clear();
    }

    public void RenderPointGraph(
    IReadOnlyList<SysVec2> curvePoints,
    IReadOnlyList<SysVec2> controlPoints,
    SysVec4 color,
    Camera2D camera,
    SysVec2 viewportSize,
    float lineWidth = 2.5f)
{
    GL.BindVertexArray(_vao);

    // 1. Линия (ломаная или сглаженный сплайн)
    if (curvePoints.Count >= 2)
    {
        UploadPoints(curvePoints);

        _lineShader.Use();
        _lineShader.SetVector2("uCameraPos", camera.Position);
        _lineShader.SetFloat("uPixelsPerUnit", camera.PixelsPerUnit);
        _lineShader.SetVector2("uViewportSize", viewportSize);
        _lineShader.SetFloat("uPointSize", 1f);
        _lineShader.SetVector4("uColor", color);

        GL.LineWidth(lineWidth);
        GL.DrawArrays(PrimitiveType.LineStrip, 0, curvePoints.Count);
    }

    // 2. Маркеры только на исходных контрольных точках
    if (controlPoints.Count > 0)
    {
        UploadPoints(controlPoints);

        GL.Enable(EnableCap.ProgramPointSize);
        _pointShader.Use();
        _pointShader.SetVector2("uCameraPos", camera.Position);
        _pointShader.SetFloat("uPixelsPerUnit", camera.PixelsPerUnit);
        _pointShader.SetVector2("uViewportSize", viewportSize);
        _pointShader.SetFloat("uPointSize", 10f);
        _pointShader.SetVector4("uColor", color);

        GL.DrawArrays(PrimitiveType.Points, 0, controlPoints.Count);
        GL.Disable(EnableCap.ProgramPointSize);
    }

    GL.BindVertexArray(0);
}

private void UploadPoints(IReadOnlyList<SysVec2> points)
{
    float[] data = new float[points.Count * 2];
    for (int i = 0; i < points.Count; i++)
    {
        data[i * 2] = points[i].X;
        data[i * 2 + 1] = points[i].Y;
    }

    GL.BindBuffer(BufferTarget.ArrayBuffer, _vbo);
    GL.BufferData(BufferTarget.ArrayBuffer, data.Length * sizeof(float), data, BufferUsageHint.StreamDraw);
}
}