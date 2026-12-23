using Raylib_cs;

namespace SantaShift.Game.Views.World;

/// <summary>Loads the game's shaders, which are written for desktop OpenGL (GLSL 330). In a browser (WebGL 2) the same text runs as GLSL ES 300.</summary>
public static class ShaderSource
{
    public static Shader Load(string vertex, string fragment) => Raylib.LoadShaderFromMemory(For(vertex), For(fragment));

    private static string For(string source) => !OperatingSystem.IsBrowser() ? source
        : source.Replace("#version 330", "#version 300 es\nprecision highp float;\nprecision highp int;\nprecision highp sampler2D;").TrimStart();
}
