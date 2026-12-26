using ImGuiNET;
using Plotato.App.UI;
using OpenTK.Graphics.OpenGL4;
using OpenTK.Mathematics;
using OpenTK.Windowing.Common;
using OpenTK.Windowing.Desktop;
using OpenTK.Windowing.GraphicsLibraryFramework;
using Plotato.Core.Camera;
using SysVec2 = System.Numerics.Vector2;
using Plotato.Rendering.Renderers;
using Plotato.Core.Graphs;
using Plotato.Core.Geometry;
using Plotato.Core.Storage;

namespace Plotato.App;

public class PlotatoWindow : GameWindow
{
    private readonly Camera2D _camera = new();
    private ImGuiController _imguiController = null!;

    private bool _isPanning;
    private SysVec2 _lastMousePos;
    private GridRenderer _gridRenderer = null!;
    private GraphRenderer _graphRenderer = null!;
    private readonly List<PointGraph> _pointGraphs = new();
    private int _selectedGraphIndex = 0;
    private readonly List<FunctionGraph> _functionGraphs = new();
    private string _jsonFilePath = "graphs.json";
    private string _storageStatus = string.Empty;

    public PlotatoWindow(GameWindowSettings gameSettings, NativeWindowSettings nativeSettings)
        : base(gameSettings, nativeSettings)
    {
    }

    protected override void OnLoad()
    {
        base.OnLoad();

        // Светлый фон в стиле Desmos
        GL.ClearColor(0.98f, 0.98f, 0.98f, 1.0f);

        _gridRenderer = new GridRenderer();
        _imguiController = new ImGuiController(ClientSize.X, ClientSize.Y);

        _graphRenderer = new GraphRenderer();
    }

    protected override void OnResize(ResizeEventArgs e)
    {
        base.OnResize(e);
        GL.Viewport(0, 0, ClientSize.X, ClientSize.Y);
        _imguiController.WindowResized(ClientSize.X, ClientSize.Y);
    }

    protected override void OnUpdateFrame(FrameEventArgs args)
    {
        base.OnUpdateFrame(args);

        if (KeyboardState.IsKeyDown(Keys.Escape))
            Close();

        HandleCameraInput();
    }

    private void HandleCameraInput()
    {
        // Не двигаем график, если курсор находится над окном ImGui
        if (ImGui.GetIO().WantCaptureMouse)
        {
            _isPanning = false;
            return;
        }

        var mousePos = new SysVec2(MouseState.X, MouseState.Y);
        var viewport = new SysVec2(ClientSize.X, ClientSize.Y);

        // Перетаскивание левой кнопкой мыши
        if (MouseState.IsButtonDown(MouseButton.Left))
        {
            if (_isPanning)
            {
                var delta = mousePos - _lastMousePos;
                _camera.Pan(delta);
            }
            _isPanning = true;
            _lastMousePos = mousePos;
        }
        else
        {
            _isPanning = false;
        }

        // Зум колёсиком мыши
        float scrollDelta = MouseState.ScrollDelta.Y;
        if (MathF.Abs(scrollDelta) > float.Epsilon)
        {
            float zoomFactor = MathF.Pow(1.15f, scrollDelta);
            _camera.ZoomAt(mousePos, viewport, zoomFactor);
        }

        // Добавление точки на график по Ctrl + ЛКМ
        if ((KeyboardState.IsKeyDown(Keys.LeftControl) || KeyboardState.IsKeyDown(Keys.RightControl)) &&
            MouseState.IsButtonPressed(MouseButton.Left) &&
            _pointGraphs.Count > 0)
        {
            var worldPt = _camera.ScreenToWorld(mousePos, viewport);
            _pointGraphs[_selectedGraphIndex].Points.Add(worldPt);
            return;
        }
    }

    protected override void OnRenderFrame(FrameEventArgs args)
    {
        base.OnRenderFrame(args);

        GL.Clear(ClearBufferMask.ColorBufferBit);

        var viewport = new SysVec2(ClientSize.X, ClientSize.Y);
        _gridRenderer.Render(_camera, viewport);
        foreach (var fn in _functionGraphs)
        {
            if (fn.IsVisible && fn.Compiled != null)
                _graphRenderer.RenderFunction(fn.Compiled.Evaluate, fn.Color, _camera, viewport);
        }
        foreach (var graph in _pointGraphs)
        {
            if (!graph.IsVisible) continue;

            if (graph.ShowPolyline)
                _graphRenderer.RenderLineStrip(graph.Points, graph.Color, _camera, viewport, lineWidth: 2.0f);

            if (graph.UseSpline)
            {
                var splinePoints = SplineBuilder.BuildCatmullRom(graph.Points);
                _graphRenderer.RenderLineStrip(splinePoints, graph.SplineColor, _camera, viewport, lineWidth: 2.5f);
            }

            _graphRenderer.RenderPoints(graph.Points, graph.Color, _camera, viewport);
        }

        // Обновление и отрисовка интерфейса ImGui
        _imguiController.Update(this, (float)args.Time);
        DrawAxisLabels(viewport);
        DrawUI();
        _imguiController.Render();

        SwapBuffers();
    }

    private void DrawUI()
    {
        ImGui.SetNextWindowPos(SysVec2.Zero, ImGuiCond.Always);
        ImGui.SetNextWindowSize(new SysVec2(340, ClientSize.Y), ImGuiCond.Always);

        var flags = ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoResize | ImGuiWindowFlags.NoCollapse;

        ImGui.Begin("Plotato: Панель управления", flags);

        var viewport = new SysVec2(ClientSize.X, ClientSize.Y);
        var mouseWorld = _camera.ScreenToWorld(new SysVec2(MouseState.X, MouseState.Y), viewport);

        ImGui.Text($"Центр камеры: ({_camera.Position.X:F2}, {_camera.Position.Y:F2})");
        ImGui.Text($"Масштаб: {_camera.PixelsPerUnit:F1} px/unit");
        ImGui.Text($"Курсор (мир): ({mouseWorld.X:F2}, {mouseWorld.Y:F2})");

        if (ImGui.Button("Сбросить вид"))
        {
            _camera.Reset();
        }

        ImGui.Separator();
        ImGui.Text("Файл проекта (JSON)");

        ImGui.SetNextItemWidth(200);
        ImGui.InputText("##filepath", ref _jsonFilePath, 260);

        if (ImGui.Button("Загрузить"))
        {
            try
            {
                var (points, functions) = GraphStorage.Load(_jsonFilePath);
                _pointGraphs.Clear();
                _pointGraphs.AddRange(points);
                _functionGraphs.Clear();
                _functionGraphs.AddRange(functions);
                _selectedGraphIndex = 0;
                _storageStatus = $"Загружено из {_jsonFilePath}";
            }
            catch (Exception ex)
            {
                _storageStatus = $"Ошибка загрузки: {ex.Message}";
            }
        }

        ImGui.SameLine();
        if (ImGui.Button("Сохранить"))
        {
            try
            {
                GraphStorage.Save(_jsonFilePath, _pointGraphs, _functionGraphs);
                _storageStatus = $"Сохранено в {_jsonFilePath}";
            }
            catch (Exception ex)
            {
                _storageStatus = $"Ошибка сохранения: {ex.Message}";
            }
        }

        if (!string.IsNullOrEmpty(_storageStatus))
        {
            ImGui.TextWrapped(_storageStatus);
        }

        ImGui.Separator();
        ImGui.Text("Графики по точкам (Ctrl + ЛКМ: добавить точку)");

        if (ImGui.Button("+ Новый график"))
        {
            _pointGraphs.Add(new PointGraph
            {
                Name = $"Ломаная {_pointGraphs.Count + 1}",
                Color = new System.Numerics.Vector4(0.18f, 0.44f, 0.70f, 1.0f)
            });
            _selectedGraphIndex = _pointGraphs.Count - 1;
        }

        for (int g = 0; g < _pointGraphs.Count; g++)
        {
            var graph = _pointGraphs[g];
            ImGui.PushID(g);

            bool visible = graph.IsVisible;
            if (ImGui.Checkbox("##vis", ref visible))
                graph.IsVisible = visible;

            ImGui.SameLine();
            var color = graph.Color;
            if (ImGui.ColorEdit4("##col", ref color, ImGuiColorEditFlags.NoInputs))
                graph.Color = color;

            ImGui.SameLine();
            bool isSelected = g == _selectedGraphIndex;
            if (ImGui.Selectable(graph.Name, isSelected, ImGuiSelectableFlags.None, new SysVec2(140, 0)))
                _selectedGraphIndex = g;

            ImGui.SameLine();
            if (ImGui.SmallButton("X"))
            {
                _pointGraphs.RemoveAt(g);
                _selectedGraphIndex = Math.Clamp(_selectedGraphIndex, 0, Math.Max(0, _pointGraphs.Count - 1));
                ImGui.PopID();
                break;
            }

            // Таблица точек для выбранного графика
            if (g == _selectedGraphIndex)
            {
                ImGui.Indent();
                bool showPolyline = graph.ShowPolyline;
                if (ImGui.Checkbox("Ломаная", ref showPolyline))
                    graph.ShowPolyline = showPolyline;

                bool useSpline = graph.UseSpline;
                if (ImGui.Checkbox("Сплайн", ref useSpline))
                    graph.UseSpline = useSpline;

                if (graph.UseSpline)
                {
                    ImGui.SameLine();
                    var splineColor = graph.SplineColor;
                    if (ImGui.ColorEdit4("Цвет сплайна##splineCol", ref splineColor, ImGuiColorEditFlags.NoInputs))
                        graph.SplineColor = splineColor;
                }
                for (int i = 0; i < graph.Points.Count; i++)
                {
                    ImGui.PushID(i);
                    var pt = graph.Points[i];

                    ImGui.SetNextItemWidth(70);
                    bool changedX = ImGui.InputFloat("##x", ref pt.X, 0, 0, "%.2f");
                    ImGui.SameLine();
                    ImGui.SetNextItemWidth(70);
                    bool changedY = ImGui.InputFloat("##y", ref pt.Y, 0, 0, "%.2f");

                    if (changedX || changedY)
                        graph.Points[i] = pt;

                    ImGui.SameLine();
                    if (ImGui.SmallButton("Удалить"))
                    {
                        graph.Points.RemoveAt(i);
                        ImGui.PopID();
                        break;
                    }
                    ImGui.PopID();
                }

                if (ImGui.SmallButton("+ Добавить точку"))
                    graph.Points.Add(SysVec2.Zero);

                ImGui.Unindent();
            }

            ImGui.PopID();
        }

        ImGui.Separator();
        ImGui.Text("Функции y = f(x)");

        if (ImGui.Button("+ Новая функция"))
        {
            _functionGraphs.Add(new FunctionGraph("x^2", new System.Numerics.Vector4(0.15f, 0.45f, 0.85f, 1.0f)));
        }

        for (int i = 0; i < _functionGraphs.Count; i++)
        {
            var fn = _functionGraphs[i];
            ImGui.PushID($"fn_{i}");

            bool visible = fn.IsVisible;
            if (ImGui.Checkbox("##vis", ref visible))
                fn.IsVisible = visible;

            ImGui.SameLine();
            var color = fn.Color;
            if (ImGui.ColorEdit4("##col", ref color, ImGuiColorEditFlags.NoInputs))
                fn.Color = color;

            ImGui.SameLine();
            string expr = fn.ExpressionText;
            ImGui.SetNextItemWidth(160);
            if (ImGui.InputText("##expr", ref expr, 128))
                fn.SetExpression(expr);

            ImGui.SameLine();
            if (ImGui.SmallButton("X"))
            {
                _functionGraphs.RemoveAt(i);
                ImGui.PopID();
                break;
            }

            if (fn.ErrorMessage != null)
            {
                ImGui.TextColored(new System.Numerics.Vector4(0.85f, 0.2f, 0.2f, 1f), $"  Ошибка: {fn.ErrorMessage}");
            }

            ImGui.PopID();
        }

        ImGui.End();
    }

    protected override void OnTextInput(TextInputEventArgs e)
    {
        base.OnTextInput(e);
        _imguiController.PressChar((char)e.Unicode);
    }

    protected override void OnMouseWheel(MouseWheelEventArgs e)
    {
        base.OnMouseWheel(e);
        _imguiController.MouseScroll(e.Offset);
    }

    protected override void OnUnload()
    {
        _imguiController.Dispose();
        _gridRenderer.Dispose();
        _graphRenderer.Dispose();
        base.OnUnload();
    }


    private void DrawAxisLabels(SysVec2 viewport)
{
    var drawList = ImGui.GetBackgroundDrawList();
    uint textColor = ImGui.GetColorU32(new System.Numerics.Vector4(0.2f, 0.2f, 0.2f, 1f));

    var (minX, minY, maxX, maxY) = _camera.GetVisibleBounds(viewport);
    float step = GridCalculator.CalculateMajorStep(_camera.PixelsPerUnit);

    var originScreen = _camera.WorldToScreen(SysVec2.Zero, viewport);
    float axisYScreen = Math.Clamp(originScreen.Y + 4f, 4f, viewport.Y - 22f);
    float axisXScreen = Math.Clamp(originScreen.X + 6f, 6f, viewport.X - 45f);

    // Подписи по оси X
    float startX = MathF.Floor(minX / step) * step;
    for (float x = startX; x <= maxX; x += step)
    {
        if (MathF.Abs(x) < step * 0.1f) continue; // Не дублируем "0"
        float sx = _camera.WorldToScreen(new SysVec2(x, 0), viewport).X;
        drawList.AddText(new SysVec2(sx + 3f, axisYScreen), textColor, GridCalculator.FormatLabel(x));
    }

    // Подписи по оси Y
    float startY = MathF.Floor(minY / step) * step;
    for (float y = startY; y <= maxY; y += step)
    {
        if (MathF.Abs(y) < step * 0.1f) continue;
        float sy = _camera.WorldToScreen(new SysVec2(0, y), viewport).Y;
        drawList.AddText(new SysVec2(axisXScreen, sy - 16f), textColor, GridCalculator.FormatLabel(y));
    }

    // Ноль в начале координат
    if (originScreen.X > 0 && originScreen.X < viewport.X &&
        originScreen.Y > 0 && originScreen.Y < viewport.Y)
    {
        drawList.AddText(new SysVec2(originScreen.X + 5f, originScreen.Y + 4f), textColor, "0");
    }
}
}