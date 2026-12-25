using System.Numerics;
using Raylib_cs;
using SantaShift.Game.Services;

namespace SantaShift.Game.Views.World;

/// <summary>
/// The sky: one dome round the camera, coloured by a small shader. It goes from an amber dusk to deep indigo, with stars, a
/// moon, a far mountain ridge and slow ribbons of northern lights. No textures and one draw call.
/// </summary>
public sealed class SkyView
{
    private const string Vertex = """
        #version 330
        in vec3 vertexPosition;
        uniform mat4 mvp;
        out vec3 dir;
        // As far away as can be: it only fills what nothing solid covers, so drawing it last costs the least.
        void main() { dir = vertexPosition; gl_Position = (mvp * vec4(vertexPosition, 1.0)).xyww; }
        """;

    private const string Fragment = """
        #version 330
        in vec3 dir;
        uniform float night;     // 0 = dusk, 1 = midnight
        uniform float storm;     // 0 = clear, 1 = blizzard
        uniform float aurora;    // strength of the northern lights
        uniform float time;
        out vec4 finalColor;

        float hash(vec2 p) { return fract(sin(dot(p, vec2(12.9898, 78.233))) * 43758.5453); }
        float noise(vec2 p)
        {
            vec2 i = floor(p), f = fract(p);
            f = f * f * (3.0 - 2.0 * f);
            return mix(mix(hash(i), hash(i + vec2(1, 0)), f.x), mix(hash(i + vec2(0, 1)), hash(i + vec2(1, 1)), f.x), f.y);
        }

        void main()
        {
            vec3 d = normalize(dir);
            float up = max(d.y, 0.0);
            vec3 horizon = mix(vec3(0.95, 0.50, 0.26), vec3(0.10, 0.14, 0.27), smoothstep(0.0, 0.75, night));
            vec3 middle  = mix(vec3(0.42, 0.27, 0.45), vec3(0.055, 0.08, 0.20), smoothstep(0.0, 0.8, night));
            vec3 zenith  = mix(vec3(0.10, 0.12, 0.30), vec3(0.018, 0.025, 0.085), night);
            // The dusk glow sits in the west (-x), fading round the rest of the horizon.
            float west = 0.55 + 0.45 * dot(normalize(vec3(d.x, 0.0, d.z) + 1e-5), normalize(vec3(-1.0, 0.0, -0.45)));
            horizon = mix(horizon, middle, (1.0 - west) * (1.0 - night) * 0.8);
            vec3 c = mix(horizon, middle, smoothstep(0.0, 0.22, up));
            c = mix(c, zenith, smoothstep(0.15, 0.75, up));

            // Stars, a few of them twinkling.
            vec2 grid = vec2(atan(d.z, d.x) * 60.0, d.y * 90.0);
            float star = hash(floor(grid));
            vec2 off = fract(grid) - 0.5;
            float glint = step(0.985, star) * smoothstep(0.28, 0.0, length(off)) * (0.6 + 0.4 * sin(time * (1.0 + star * 3.0) + star * 90.0));
            c += vec3(0.85, 0.9, 1.0) * glint * smoothstep(0.25, 0.8, night) * smoothstep(0.08, 0.3, up);

            // A big low moon in the north-east.
            vec3 moonDir = normalize(vec3(0.62, 0.50, -0.72));
            float m = dot(d, moonDir);
            c += vec3(1.0, 0.96, 0.84) * (smoothstep(0.9982, 0.9988, m) * 0.85 + pow(max(m, 0.0), 220.0) * 0.22) * (0.35 + 0.65 * night);

            // Northern lights: curtains hanging from slowly wandering lines.
            if (aurora > 0.001 && d.y > 0.04)
            {
                float az = atan(d.x, -d.z);
                for (int k = 0; k < 3; k++)
                {
                    float fk = float(k);
                    float line = 0.27 + 0.11 * fk + 0.075 * sin(az * (2.1 + fk) + time * (0.05 + 0.018 * fk) + fk * 2.0)
                               + 0.05 * noise(vec2(az * 3.0 + time * 0.07, fk * 7.0));
                    float h = d.y - line;
                    float curtain = smoothstep(-0.012, 0.012, h) * exp(-max(h, 0.0) * (9.0 - 1.5 * fk));
                    float rays = 0.45 + 0.55 * noise(vec2(az * 42.0 + time * 0.35 + fk * 11.0, time * 0.12));
                    float fade = smoothstep(2.6, 0.9, abs(az - 0.25 + 0.5 * fk));
                    vec3 tint = mix(vec3(0.16, 0.95, 0.52), vec3(0.55, 0.28, 0.95), clamp(h * 4.2 + 0.12 * fk, 0.0, 1.0));
                    c += tint * curtain * rays * fade * aurora * 0.42;
                }
            }

            // A dark ridge of mountains all round, snow on its shoulders.
            float az2 = atan(d.z, d.x);
            float ridge = 0.055 + 0.05 * noise(vec2(az2 * 5.0, 1.0)) + 0.022 * noise(vec2(az2 * 17.0, 4.0));
            vec3 rock = mix(vec3(0.27, 0.22, 0.36), vec3(0.052, 0.07, 0.15), night);
            rock += vec3(0.10, 0.11, 0.14) * smoothstep(ridge - 0.03, ridge, d.y) * noise(vec2(az2 * 40.0, d.y * 60.0));
            c = mix(rock, c, smoothstep(ridge - 0.002, ridge + 0.002, d.y));

            vec3 white = mix(vec3(0.50, 0.44, 0.50), vec3(0.17, 0.20, 0.29), night);
            c = mix(c, white, storm * (0.86 - 0.25 * up));
            finalColor = vec4(c, 1.0);
        }
        """;

    private readonly Shader _shader;
    private readonly Model _dome;
    private readonly bool _valid;
    private readonly int _night, _storm, _aurora, _time;

    public unsafe SkyView()
    {
        _shader = ShaderSource.Load(Vertex, Fragment);
        _valid = Raylib.IsShaderValid(_shader);
        if (!_valid) return;
        _dome = Raylib.LoadModelFromMesh(Raylib.GenMeshSphere(1, 24, 48));
        _dome.Materials[0].Shader = _shader;
        _night = Raylib.GetShaderLocation(_shader, "night");
        _storm = Raylib.GetShaderLocation(_shader, "storm");
        _aurora = Raylib.GetShaderLocation(_shader, "aurora");
        _time = Raylib.GetShaderLocation(_shader, "time");
    }

    /// <summary>Call after everything solid and before anything see-through.</summary>
    public void Draw(Vector3 camera, float night, float storm, float aurora, double time)
    {
        if (!_valid) { Raylib.ClearBackground(new Color(14, 18, 40, 255)); return; }
        Raylib.SetShaderValue(_shader, _night, night, ShaderUniformDataType.Float);
        Raylib.SetShaderValue(_shader, _storm, storm, ShaderUniformDataType.Float);
        Raylib.SetShaderValue(_shader, _aurora, aurora, ShaderUniformDataType.Float);
        Raylib.SetShaderValue(_shader, _time, (float)(time % 3600), ShaderUniformDataType.Float);
        Rlgl.DisableBackfaceCulling(); // seen from inside
        Rlgl.DisableDepthMask();
        Direct.DrawModel(_dome, camera, 50f, Color.White);
        Rlgl.EnableDepthMask();
        Rlgl.EnableBackfaceCulling();
    }
}
