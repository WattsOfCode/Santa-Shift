using System.Numerics;
using System.Runtime.InteropServices;
using Raylib_cs;

namespace SantaShift.Game.Services;

/// <summary>
/// The two Raylib calls a frame makes by the hundred, declared here instead of taken from Raylib-cs. In the browser Raylib-cs can't be compiled
/// ahead (see SantaShift.Web.csproj), and calling through it took a fifth of every frame, which a phone can't spare. Elsewhere there is no difference.
/// </summary>
public static class Direct
{
    [DllImport("raylib", CallingConvention = CallingConvention.Cdecl)]
    public static extern void DrawModel(Model model, Vector3 position, float scale, Color tint);

    [DllImport("raylib", CallingConvention = CallingConvention.Cdecl)]
    public static extern void DrawModelEx(Model model, Vector3 position, Vector3 rotationAxis, float rotationAngle, Vector3 scale, Color tint);
}
