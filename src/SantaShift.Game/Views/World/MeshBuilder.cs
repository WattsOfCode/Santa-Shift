using System.Numerics;
using Raylib_cs;

namespace SantaShift.Game.Views.World;

/// <summary>
/// Builds flat-shaded, vertex-coloured meshes in code, for the things that follow from data instead of a Blender file: the
/// hills, the sled run and the forest (yard.json's sled points shape all three). One mesh is one draw call, however many
/// trees are in it.
/// </summary>
public sealed class MeshBuilder
{
    private readonly List<Vector3> _positions = [];
    private readonly List<Vector3> _normals = [];
    private readonly List<Color> _colours = [];

    public int Triangles => _positions.Count / 3;

    /// <summary>A triangle, corners anticlockwise seen from its front.</summary>
    public void Triangle(Vector3 a, Vector3 b, Vector3 c, Color ca, Color cb, Color cc)
    {
        var n = Vector3.Cross(b - a, c - a);
        if (n.LengthSquared() < 1e-12f) return;
        n = Vector3.Normalize(n);
        _positions.Add(a); _positions.Add(b); _positions.Add(c);
        _colours.Add(ca); _colours.Add(cb); _colours.Add(cc);
        for (int i = 0; i < 3; i++) _normals.Add(n);
    }

    public void Triangle(Vector3 a, Vector3 b, Vector3 c, Color colour) => Triangle(a, b, c, colour, colour, colour);

    /// <summary>A four-cornered patch, corners anticlockwise from the front.</summary>
    public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color ca, Color cb, Color cc, Color cd)
    {
        Triangle(a, b, c, ca, cb, cc);
        Triangle(a, c, d, ca, cc, cd);
    }

    public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color colour) => Quad(a, b, c, d, colour, colour, colour, colour);

    /// <summary>A cone standing on <paramref name="foot"/> (no base).</summary>
    public void Cone(Vector3 foot, float radius, float height, int sides, Color low, Color high, float turn = 0)
    {
        var tip = foot + new Vector3(0, height, 0);
        for (int i = 0; i < sides; i++)
        {
            float a = turn + i * MathF.Tau / sides, b = turn + (i + 1) * MathF.Tau / sides;
            Triangle(foot + new Vector3(MathF.Cos(b) * radius, 0, MathF.Sin(b) * radius),
                foot + new Vector3(MathF.Cos(a) * radius, 0, MathF.Sin(a) * radius), tip, low, low, high);
        }
    }

    /// <summary>A flat disc facing up.</summary>
    public void Disc(Vector3 centre, float radius, int sides, Color colour)
    {
        for (int i = 0; i < sides; i++)
        {
            float a = i * MathF.Tau / sides, b = (i + 1) * MathF.Tau / sides;
            Triangle(centre, centre + new Vector3(MathF.Cos(b) * radius, 0, MathF.Sin(b) * radius),
                centre + new Vector3(MathF.Cos(a) * radius, 0, MathF.Sin(a) * radius), colour);
        }
    }

    /// <summary>Sends it to the graphics card as a model (Raylib owns the memory from here on).</summary>
    public unsafe Model Build()
    {
        int n = _positions.Count;
        var mesh = new Mesh { VertexCount = n, TriangleCount = n / 3 };
        mesh.Vertices = (float*)Raylib.MemAlloc((uint)(n * 3 * sizeof(float)));
        mesh.Normals = (float*)Raylib.MemAlloc((uint)(n * 3 * sizeof(float)));
        mesh.TexCoords = (float*)Raylib.MemAlloc((uint)(n * 2 * sizeof(float)));
        mesh.Colors = (byte*)Raylib.MemAlloc((uint)(n * 4));
        for (int i = 0; i < n; i++)
        {
            ((Vector3*)mesh.Vertices)[i] = _positions[i];
            ((Vector3*)mesh.Normals)[i] = _normals[i];
            ((Vector2*)mesh.TexCoords)[i] = Vector2.Zero;
            ((Color*)mesh.Colors)[i] = _colours[i];
        }
        Raylib.UploadMesh(ref mesh, false);
        return Raylib.LoadModelFromMesh(mesh);
    }
}
