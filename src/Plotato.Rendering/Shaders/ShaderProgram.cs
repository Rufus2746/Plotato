using OpenTK.Graphics.OpenGL4;
using SysVec2 = System.Numerics.Vector2;
using SysVec4 = System.Numerics.Vector4;

namespace Plotato.Rendering.Shaders;

public class ShaderProgram : IDisposable
{
    public int Handle { get; }

    public ShaderProgram(string vertexSource, string fragmentSource)
    {
        int vs = Compile(ShaderType.VertexShader, vertexSource);
        int fs = Compile(ShaderType.FragmentShader, fragmentSource);

        Handle = GL.CreateProgram();
        GL.AttachShader(Handle, vs);
        GL.AttachShader(Handle, fs);
        GL.LinkProgram(Handle);

        GL.GetProgram(Handle, GetProgramParameterName.LinkStatus, out int status);
        if (status == 0)
            throw new Exception($"Ошибка линковки шейдера: {GL.GetProgramInfoLog(Handle)}");

        GL.DetachShader(Handle, vs);
        GL.DetachShader(Handle, fs);
        GL.DeleteShader(vs);
        GL.DeleteShader(fs);
    }

    public void Use() => GL.UseProgram(Handle);

    public void SetFloat(string name, float value) =>
        GL.Uniform1(GL.GetUniformLocation(Handle, name), value);

    public void SetVector2(string name, SysVec2 value) =>
        GL.Uniform2(GL.GetUniformLocation(Handle, name), value.X, value.Y);

    public void SetVector4(string name, SysVec4 value) =>
        GL.Uniform4(GL.GetUniformLocation(Handle, name), value.X, value.Y, value.Z, value.W);

    private static int Compile(ShaderType type, string source)
    {
        int shader = GL.CreateShader(type);
        GL.ShaderSource(shader, source);
        GL.CompileShader(shader);

        GL.GetShader(shader, ShaderParameter.CompileStatus, out int status);
        if (status == 0)
            throw new Exception($"Ошибка компиляции {type}: {GL.GetShaderInfoLog(shader)}");

        return shader;
    }

    public void Dispose() => GL.DeleteProgram(Handle);
}