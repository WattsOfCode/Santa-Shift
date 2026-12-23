using System.Numerics;
using Raylib_cs;

namespace SantaShift.Game.Services;

/// <summary>
/// Welds a model's meshes together when it is loaded. A Blender model arrives as one mesh for each material, and every mesh costs the
/// CPU a draw call, which is what a frame of this game spends most of its time on. All our materials are plain colours, so the
/// colour can live in the vertices instead: a house of 28 meshes becomes two or three, and looks exactly the same.
/// Meshes stay apart only when their glow differs (it is a setting of the draw), or when <c>keep</c> says a colour is changed in play.
/// </summary>
public static unsafe class MeshMerger
{
    private const int MostVertices = 65535; // indices are 16-bit

    /// <param name="keep">True for a material colour that is changed later (the elf's hat): it keeps a material of its own.</param>
    public static Model Merge(Model model, Func<Color, bool>? keep = null)
    {
        if (model.MeshCount < 2) return model;
        bool rigged = model.Skeleton.BoneCount > 0;
        var groups = new List<(Color Glow, Color Tint, List<int> Meshes, int Vertices)>();
        for (int i = 0; i < model.MeshCount; i++)
        {
            ref var mesh = ref model.Meshes[i];
            var maps = model.Materials[model.MeshMaterial[i]].Maps;
            var colour = maps[(int)MaterialMapIndex.Albedo].Color;
            uint texture = maps[(int)MaterialMapIndex.Albedo].Texture.Id;
            // Anything out of the ordinary (a texture, see-through, no normals, missing bones): leave the model as it came.
            if ((texture != 0 && texture != Rlgl.GetTextureIdDefault()) || colour.A != 255 || mesh.Vertices == null || mesh.Normals == null || mesh.Colors != null
                || mesh.VertexCount > MostVertices || (rigged && (mesh.BoneIndices == null || mesh.BoneWeights == null))) return model;
            var glow = maps[(int)MaterialMapIndex.Emission].Color;
            var tint = keep?.Invoke(colour) == true ? colour : Color.White;
            int at = groups.FindIndex(g => Same(g.Glow, glow) && Same(g.Tint, tint) && g.Vertices + model.Meshes[i].VertexCount <= MostVertices);
            if (at < 0) { groups.Add((glow, tint, [i], mesh.VertexCount)); continue; }
            groups[at].Meshes.Add(i);
            groups[at] = groups[at] with { Vertices = groups[at].Vertices + mesh.VertexCount };
        }
        if (groups.Count == model.MeshCount) return model;

        var merged = model;
        merged.MeshCount = merged.MaterialCount = groups.Count;
        merged.Meshes = Allocate<Mesh>(groups.Count);
        merged.Materials = Allocate<Material>(groups.Count);
        merged.MeshMaterial = Allocate<int>(groups.Count);
        for (int g = 0; g < groups.Count; g++)
        {
            merged.Meshes[g] = Weld(model, groups[g].Meshes, groups[g].Vertices, !Same(groups[g].Tint, Color.White), rigged);
            Raylib.UploadMesh(&merged.Meshes[g], false);
            merged.Materials[g] = Raylib.LoadMaterialDefault();
            merged.Materials[g].Maps[(int)MaterialMapIndex.Albedo].Color = groups[g].Tint;
            merged.Materials[g].Maps[(int)MaterialMapIndex.Emission].Color = groups[g].Glow;
            merged.MeshMaterial[g] = g;
        }

        // The old meshes go; the skeleton and pose arrays now belong to the merged model.
        for (int i = 0; i < model.MeshCount; i++) Raylib.UnloadMesh(model.Meshes[i]);
        return merged;
    }

    private static bool Same(Color a, Color b) => a.R == b.R && a.G == b.G && a.B == b.B;

    private static T* Allocate<T>(int count) where T : unmanaged => (T*)Raylib.MemAlloc((uint)(count * sizeof(T)));

    private static Mesh Weld(Model model, List<int> parts, int vertices, bool plain, bool rigged)
    {
        int triangles = parts.Sum(i => model.Meshes[i].TriangleCount);
        var mesh = new Mesh
        {
            VertexCount = vertices, TriangleCount = triangles,
            Vertices = Allocate<float>(vertices * 3), Normals = Allocate<float>(vertices * 3), TexCoords = Allocate<float>(vertices * 2),
            Colors = Allocate<byte>(vertices * 4), Indices = Allocate<ushort>(triangles * 3),
        };
        if (rigged)
        {
            mesh.AnimVertices = Allocate<float>(vertices * 3);
            mesh.AnimNormals = Allocate<float>(vertices * 3);
            mesh.BoneWeights = Allocate<float>(vertices * 4);
            mesh.BoneIndices = AllocateLike(model.Meshes[parts[0]].BoneIndices, vertices * 4);
            mesh.BoneCount = model.Meshes[parts[0]].BoneCount;
        }
        int v = 0, n = 0;
        foreach (int i in parts)
        {
            ref var from = ref model.Meshes[i];
            int count = from.VertexCount;
            Copy(from.Vertices, mesh.Vertices + v * 3, count * 3);
            Copy(from.Normals, mesh.Normals + v * 3, count * 3);
            if (from.TexCoords != null) Copy(from.TexCoords, mesh.TexCoords + v * 2, count * 2);
            var c = plain ? Color.White : model.Materials[model.MeshMaterial[i]].Maps[(int)MaterialMapIndex.Albedo].Color;
            for (int k = 0; k < count; k++) ((Color*)mesh.Colors)[v + k] = c;
            if (rigged)
            {
                Copy(from.Vertices, mesh.AnimVertices + v * 3, count * 3);
                Copy(from.Normals, mesh.AnimNormals + v * 3, count * 3);
                Copy(from.BoneWeights, mesh.BoneWeights + v * 4, count * 4);
                Copy(from.BoneIndices, mesh.BoneIndices + v * 4, count * 4);
            }
            for (int k = 0; k < from.TriangleCount * 3; k++) mesh.Indices[n + k] = (ushort)(v + (from.Indices != null ? from.Indices[k] : k));
            v += count;
            n += from.TriangleCount * 3;
        }
        return mesh;
    }

    private static T* AllocateLike<T>(T* _, int count) where T : unmanaged => Allocate<T>(count);

    private static void Copy<T>(T* from, T* to, int count) where T : unmanaged => new ReadOnlySpan<T>(from, count).CopyTo(new Span<T>(to, count));
}
