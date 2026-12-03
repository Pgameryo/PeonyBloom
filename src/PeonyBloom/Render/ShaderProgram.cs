using System.Numerics;
using System.Text.RegularExpressions;
using PeonyBloom.Config;
using Silk.NET.OpenGL;

namespace PeonyBloom.Render;

public sealed partial class ShaderProgram
{
    static readonly List<ShaderProgram> All = [];
    readonly GL _gl;
    readonly (ShaderType type, string file)[] _stages;
    readonly Dictionary<string, int> _locations = [];
    readonly HashSet<string> _files = [];
    DateTime _stamp;
    uint _id;

    public ShaderProgram(GL gl, string vert, string frag) : this(gl, (ShaderType.VertexShader, vert), (ShaderType.FragmentShader, frag)) { }
    public ShaderProgram(GL gl, params (ShaderType, string)[] stages)
    {
        _gl = gl; _stages = stages;
        _id = Build();
        All.Add(this);
    }

    public static void PollReload()
    {
        foreach (var p in All)
        {
            if (p.Stamp() == p._stamp) continue;
            try
            {
                uint id = p.Build();
                p._gl.DeleteProgram(p._id);
                p._id = id;
                p._locations.Clear();
            }
            catch (Exception e) when (e is InvalidOperationException or IOException) { Console.Error.WriteLine(e.Message); }
        }
    }

    DateTime Stamp() => _files.Count == 0 ? default : _files.Max(File.GetLastWriteTimeUtc);

    [GeneratedRegex("^\\s*#include\\s+\"([^\"]+)\"", RegexOptions.Multiline)]
    private static partial Regex Include();

    string Source(string file)
    {
        var path = Path.Combine(Settings.ContentRoot, "Shaders", file);
        _files.Add(path);
        return Include().Replace(File.ReadAllText(path), m => Source(m.Groups[1].Value));
    }

    uint Build()
    {
        uint prog = _gl.CreateProgram();
        try
        {
            foreach (var (type, file) in _stages)
            {
                string src = Source(file);
                uint s = _gl.CreateShader(type);
                _gl.ShaderSource(s, src);
                _gl.CompileShader(s);
                if (_gl.GetShader(s, ShaderParameterName.CompileStatus) == 0)
                    throw new InvalidOperationException($"{file}: {_gl.GetShaderInfoLog(s)}");
                _gl.AttachShader(prog, s);
                _gl.DeleteShader(s);
            }
            _gl.LinkProgram(prog);
            if (_gl.GetProgram(prog, ProgramPropertyARB.LinkStatus) == 0)
                throw new InvalidOperationException($"link {_stages[^1].file}: {_gl.GetProgramInfoLog(prog)}");
            _stamp = Stamp();
            return prog;
        }
        catch (Exception e)
        {
            _gl.DeleteProgram(prog);
            if (e is not IOException) _stamp = Stamp();
            throw;
        }
    }

    public ShaderProgram Use() { _gl.UseProgram(_id); return this; }
    int Loc(string n)
    {
        if (!_locations.TryGetValue(n, out int l)) _locations[n] = l = _gl.GetUniformLocation(_id, n);
        return l;
    }
    public void Set(string n, int v) => _gl.Uniform1(Loc(n), v);
    public void Set(string n, float v) => _gl.Uniform1(Loc(n), v);
    public void Set(string n, Vector2 v) => _gl.Uniform2(Loc(n), v.X, v.Y);
    public void Set(string n, Vector3 v) => _gl.Uniform3(Loc(n), v.X, v.Y, v.Z);
    public void Set(string n, Vector4 v) => _gl.Uniform4(Loc(n), v.X, v.Y, v.Z, v.W);
    public unsafe void Set(string n, Matrix4x4 m) => _gl.UniformMatrix4(Loc(n), 1, false, (float*)&m);
    public unsafe void Set(string n, ReadOnlySpan<Vector3> v) { fixed (Vector3* p = v) _gl.Uniform3(Loc(n), (uint)v.Length, (float*)p); }
    public void Texture(string n, int unit, uint tex, TextureTarget target = TextureTarget.Texture2D)
    {
        _gl.ActiveTexture(TextureUnit.Texture0 + unit);
        _gl.BindTexture(target, tex);
        Set(n, unit);
    }
}
