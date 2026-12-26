using OpenTK.Mathematics;
using OpenTK.Windowing.Common;
using OpenTK.Windowing.Desktop;
using Plotato.App;

var nativeSettings = new NativeWindowSettings
{
    ClientSize = new Vector2i(1280, 720),
    WindowState = WindowState.Maximized,
    Title = "Plotato — Графический калькулятор",
    APIVersion = new Version(3, 3),
    Flags = ContextFlags.ForwardCompatible,
    NumberOfSamples = 4 // Сглаживание MSAA 4x для чётких линий
};

using var window = new PlotatoWindow(GameWindowSettings.Default, nativeSettings);
window.Run();