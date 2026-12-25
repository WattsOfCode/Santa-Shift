using System.Numerics;
using Raylib_cs;
using SantaShift.Core.Models;
using SantaShift.Game.Services;

namespace SantaShift.Game.Views.World;

/// <summary>
/// The panes of the arched windows: clear in the middle, frosted feathers creeping in from the edges, a cold tint. One
/// see-through patch per window and no refraction, so it costs next to nothing. The size matches prop_window_arched
/// (tools/blender/make_winter_models.py).
/// </summary>
public sealed class WindowGlass
{
    private const string Vertex = """
        #version 330
        in vec3 vertexPosition;
        uniform mat4 mvp;
        out vec2 at;
        void main() { at = vertexPosition.xy; gl_Position = mvp * vec4(vertexPosition, 1.0); }
        """;

    private const string Fragment = """
        #version 330
        in vec2 at;
        uniform float frost;   // 0 = a mild evening, 1 = a blizzard outside
        out vec4 finalColor;
        float hash(vec2 p) { return fract(sin(dot(p, vec2(41.3, 289.1))) * 43758.5453); }
        float noise(vec2 p)
        {
            vec2 i = floor(p), f = fract(p);
            f = f * f * (3.0 - 2.0 * f);
            return mix(mix(hash(i), hash(i + vec2(1, 0)), f.x), mix(hash(i + vec2(0, 1)), hash(i + vec2(1, 1)), f.x), f.y);
        }
        void main()
        {
            const float HALF = 1.08, SILL = 0.95, SPRING = 2.58, RISE = 0.75;
            // Distance to the nearest edge: the sides, the sill, or the arch above.
            float edge = min(HALF - abs(at.x), at.y - SILL);
            vec2 a = vec2(at.x / HALF, max(at.y - SPRING, 0.0) / RISE);
            edge = min(edge, (1.0 - length(a)) * RISE + step(at.y, SPRING) * 9.0);
            // Every small pane gets a little frost of its own along its bars.
            vec2 pane = vec2(abs(fract((at.x + 0.38) / 0.76) - 0.5) * 0.76, 0.0);
            float bars = 0.38 - pane.x;
            float feather = noise(at * 9.0) * 0.16 + noise(at * 27.0) * 0.08;
            float reach = 0.16 + 0.26 * frost;
            float f = smoothstep(reach + 0.12, 0.0, edge + feather * 0.9 - 0.05);
            f = max(f, 0.35 * smoothstep(0.07 + 0.06 * frost, 0.0, bars + feather * 0.35));
            float sparkle = 0.85 + 0.15 * noise(at * 60.0);
            finalColor = vec4(vec3(0.72, 0.82, 0.95) * sparkle, clamp(f * 0.72 + 0.045, 0.0, 0.85));
        }
        """;

    private const string WindowModel = "prop_window_arched";
    private readonly Shader _shader;
    private readonly Model _pane;
    private readonly bool _valid;
    private readonly int _frost;

    public unsafe WindowGlass()
    {
        _shader = ShaderSource.Load(Vertex, Fragment);
        _valid = Raylib.IsShaderValid(_shader);
        var b = new MeshBuilder();
        b.Quad(new(-1.08f, 0.95f, -0.1f), new(1.08f, 0.95f, -0.1f), new(1.08f, 3.33f, -0.1f), new(-1.08f, 3.33f, -0.1f), Color.White);
        _pane = b.Build();
        if (!_valid) return;
        _pane.Materials[0].Shader = _shader;
        _frost = Raylib.GetShaderLocation(_shader, "frost");
    }

    /// <summary>Call after everything solid.</summary>
    public void Draw(IReadOnlyList<Prop> props, WorldSpace world, float storm)
    {
        if (!_valid) return;
        Raylib.SetShaderValue(_shader, _frost, storm, ShaderUniformDataType.Float);
        Rlgl.DisableDepthMask();
        Rlgl.DisableBackfaceCulling();
        foreach (var p in props)
            if (p.Model == WindowModel) Direct.DrawModelEx(_pane, world.ToWorld(p.Position), Vector3.UnitY, (float)p.Yaw, Vector3.One, Color.White);
        Rlgl.EnableBackfaceCulling();
        Rlgl.EnableDepthMask();
    }
}
