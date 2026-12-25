using Raylib_cs;
using System.Numerics;
using SantaShift.Core.Content;

namespace SantaShift.Game.Services;

/// <summary>
/// Hands out Blender models by file name. Swappable. If a model is missing or fails to load,
/// <see cref="TryGetModel"/> returns false and the view draws grey-box shapes instead,
/// so art can be added or replaced at any time without code changes.
/// </summary>
public interface IAssetLibrary : IDisposable
{
    bool TryGetModel(string? fileName, out Model model);

    /// <summary>The animations stored in a model file (for the elf: Idle, Walk, Work). Empty if it has none.</summary>
    IReadOnlyList<ModelAnimation> Animations(string fileName);

    /// <summary>
    /// A painted picture (a toy's, by toy id) and the lit square it is drawn on: 1 x 1 m, lying flat facing up, already
    /// wearing the picture. False when there is no such picture.
    /// </summary>
    bool TryGetPicture(string? id, out Texture2D picture, out Model quad);
}

public sealed class AssetLibrary : IAssetLibrary
{
    public const string ElfModel = "elf.glb";
    public const string KitModel = "kit_crate.glb";
    public const string RibbonModel = "ribbon_bow.glb";
    public const string RoomModel = "room.glb";
    public const string HammerModel = "hammer.glb";
    public const string CoalModel = "coal_lump.glb";
    public const string ShovelModel = "shovel.glb";
    public const string SupplyCrateModel = "supply_crate.glb";
    public const string SpoolModel = "ribbon_spool.glb";
    public const string GuideArrowModel = "guide_arrow.glb";

    /// <summary>The toy cart's parts, in the order they are built (tuning.json cart.parts): each holds just that piece.</summary>
    public static readonly string[] CartModels = ["cart_wheels.glb", "cart_tray.glb", "cart_handle.glb"];

    public const string DoorLeafModel = "door_leaf.glb", ScarfModel = "elf_scarf.glb", MoustacheModel = "yard_moustache.glb", MugModel = "yard_mug.glb";

    /// <summary>Models the winter update draws by name (the rest are named in yard.json and tavern.json).</summary>
    public static readonly string[] WinterModels =
    [
        DoorLeafModel, ScarfModel, MoustacheModel, MugModel, "elf_vest_runner.glb", "elf_vest_ribbon.glb", "elf_vest_stocker.glb",
        "yard_sled.glb", "yard_sled_gate.glb", "yard_ramp.glb", "yard_sled_hut.glb", "yard_token.glb", "yard_candy_ring.glb",
        "yard_target_elf.glb", "yard_target_deer.glb", "yard_snowball.glb", "yard_snowman_face.glb", "yard_hat_top.glb", "yard_hat_santa.glb",
        "yard_hat_bucket.glb", "yard_reindeer.glb", "yard_sleigh.glb", "yeti.glb", "santa_figure.glb", "santa_head.glb", "santa_upper.glb", "santa_fore.glb", "santa_mug.glb", "santa_page.glb", "santa_roll.glb", "santa_quill.glb",
        "mrs_claus.glb", "mrs_head.glb", "mrs_upper.glb", "mrs_fore.glb", "mrs_foot.glb", "mrs_tray.glb", "mrs_spoon.glb", "mrs_duster.glb", "santa_hall.glb", "quarters_room.glb",
        "elf_accordion.glb", "elf_drum.glb", "elf_fiddle.glb", "yard_deer_shape.glb", "yard_sleigh_shape.glb", "tavern_room.glb", "deco_star.glb",
    ];

    private readonly string _modelDirectory;
    private readonly Dictionary<string, Model> _models = new();
    private readonly Dictionary<string, (nint Pointer, ModelAnimation[] List)> _animations = new();
    private readonly Dictionary<string, Texture2D> _pictures = new();
    private Model _quad;
    private bool _hasQuad;
    private Action<Model>? _prepare;

    public AssetLibrary(string modelDirectory) => _modelDirectory = modelDirectory;

    /// <summary>Keeps a painted picture (the library unloads it). Pictures are drawn on a shared, lit square.</summary>
    public void AddPicture(string id, Texture2D picture)
    {
        if (!_hasQuad)
        {
            _quad = Raylib.LoadModelFromMesh(Raylib.GenMeshPlane(1, 1, 1, 1));
            _prepare?.Invoke(_quad);
            _hasQuad = true;
        }
        if (_pictures.Remove(id, out var old)) Raylib.UnloadTexture(old);
        _pictures[id] = picture;
    }

    public unsafe bool TryGetPicture(string? id, out Texture2D picture, out Model quad)
    {
        quad = _quad;
        if (id != null && _hasQuad && _pictures.TryGetValue(id, out picture))
        {
            _quad.Materials[0].Maps[(int)MaterialMapIndex.Albedo].Texture = picture;
            return true;
        }
        picture = default;
        return false;
    }

    /// <summary>Loads every model the content mentions, once, at startup (no loading during play). Each value is how much is done, 0 to 1.</summary>
    public IEnumerable<double> Preload(GameContent content, Action<Model>? prepare = null)
    {
        _prepare = prepare;
        var names = new HashSet<string> { ElfModel, KitModel, RibbonModel, RoomModel, HammerModel, CoalModel, ShovelModel, SupplyCrateModel, SpoolModel, GuideArrowModel };
        names.UnionWith(CartModels);
        foreach (var toy in content.Toys)
        {
            if (toy.Model != null) names.Add(toy.Model);
            if (toy.BotchedModel != null) names.Add(toy.BotchedModel);
            foreach (var part in toy.Parts)
            {
                if (part.Model != null) names.Add(part.Model);
                if (part.RepeatModel != null) names.Add(part.RepeatModel);
            }
        }
        foreach (var station in content.Stations) if (station.Model != null) names.Add(station.Model);
        foreach (var prop in content.Props) names.Add(PropFile(prop.Model));
        names.UnionWith(WinterModels);
        names.UnionWith(content.Winter.Shop.SelectMany(i => i.Pieces).Select(p => PropFile(p.Model)));
        foreach (var prop in content.Winter.Yard.Props.Concat(content.Winter.Tavern.Props).Concat(content.Winter.North.Santa.Props).Concat(content.Winter.North.Quarters.Props)) names.Add(PropFile(prop.Model));

        int done = 0;
        foreach (var name in names)
        {
            Load(name, prepare);
            if (++done % 16 == 0) yield return done / (double)names.Count;
        }
    }

    private unsafe void Load(string name, Action<Model>? prepare)
    {
        string path = Path.Combine(_modelDirectory, name);
        if (!File.Exists(path)) return;
        var model = Raylib.LoadModel(path);
        if (model.MeshCount == 0) { Raylib.UnloadModel(model); return; }
        // The elf's hat is recoloured in play (see ElfFigure.SetHat), so its red keeps a mesh of its own.
        model = MeshMerger.Merge(model, name == ElfModel ? c => Math.Abs(c.R - 186) + Math.Abs(c.G - 45) + Math.Abs(c.B - 51) < 40 : null);
        prepare?.Invoke(model);
        _models[name] = model;

        if (model.Skeleton.BoneCount == 0) return;
        int count = 0;
        var anims = Raylib.LoadModelAnimations(path, ref count);
        if (anims == null || count == 0) return;
        var list = new ModelAnimation[count];
        for (int i = 0; i < count; i++)
        {
            list[i] = anims[i];
#if DEBUG
            Console.WriteLine($"[anim] {name}: {list[i].NameToString()}, {list[i].KeyFrameCount} key frames, {list[i].BoneCount} bones");
#endif
        }
        _animations[name] = ((nint)anims, list);
    }

    /// <summary>
    /// Draws every model once, unseen, while the game loads: a graphics driver only really takes a model in when it is first drawn, and
    /// that shouldn't happen in the middle of a shift.
    /// </summary>
    public void WarmUp(RenderTexture2D target)
    {
        Raylib.BeginTextureMode(target);
        Raylib.BeginMode3D(new Camera3D { Position = new(0, 2, 12), Target = Vector3.Zero, Up = Vector3.UnitY, FovY = 60, Projection = CameraProjection.Perspective });
        foreach (var model in _models.Values) Direct.DrawModel(model, Vector3.Zero, 1, Color.White);
        Raylib.EndMode3D();
        Raylib.EndTextureMode();
    }

    public IReadOnlyList<ModelAnimation> Animations(string fileName) =>
        _animations.TryGetValue(fileName, out var a) ? a.List : [];

    public IReadOnlyCollection<string> LoadedModels => _models.Keys;

    /// <summary>The model file for a prop name from the room layout ("prop_tree" -> "prop_tree.glb").</summary>
    public static string PropFile(string model) => model.EndsWith(".glb", StringComparison.OrdinalIgnoreCase) ? model : model + ".glb";

    public bool TryGetModel(string? fileName, out Model model)
    {
        if (fileName != null && _models.TryGetValue(fileName, out model)) return true;
        model = default;
        return false;
    }

    public unsafe void Dispose()
    {
        foreach (var (pointer, list) in _animations.Values) Raylib.UnloadModelAnimations((ModelAnimation*)pointer, list.Length);
        _animations.Clear();
        foreach (var model in _models.Values) Raylib.UnloadModel(model);
        _models.Clear();
        foreach (var picture in _pictures.Values) Raylib.UnloadTexture(picture);
        _pictures.Clear();
        if (_hasQuad)
        {
            // The pictures are unloaded already: leave Raylib's default texture for the model to (not) unload.
            _quad.Materials[0].Maps[(int)MaterialMapIndex.Albedo].Texture = new Texture2D { Id = Rlgl.GetTextureIdDefault() };
            Raylib.UnloadModel(_quad);
            _hasQuad = false;
        }
    }
}
