using SantaShift.Core.Content;
using SantaShift.Core.Models;
using SantaShift.Core.Persistence;
using SantaShift.Game.Services;
using SantaShift.Game.Views.World;

namespace SantaShift.Game.App;

/// <summary>The shared parts every controller needs. Created once by <see cref="GameApp"/>.</summary>
public sealed class GameServices
{
    public required GameContent Content { get; init; }
    public required RenderSettings Render { get; init; }
    public required IInputService Input { get; init; }
    public required IAudioService Audio { get; init; }
    public required IAssetLibrary Assets { get; init; }
    public required SaveData Save { get; init; }
    public required SceneManager Scenes { get; init; }
    public required WorldSpace World { get; init; }

    public required Settings Settings { get; init; }
    public required PersonalBest Best { get; set; }

    /// <summary>Lifetime totals and unlocks, kept between runs.</summary>
    public required PlayerProgress Progress { get; set; }

    public void SaveProgress() => Save.SaveProgress(Progress);

    /// <summary>
    /// Start from scratch: forgets the unlocks, lifetime totals, chosen hat and best scores, and saves that at once.
    /// Settings and controls are kept.
    /// </summary>
    public void ResetProgress()
    {
        Progress = new PlayerProgress();
        Best = new PersonalBest();
        Save.SaveProgress(Progress);
        Save.SaveBest(Best);
    }

    /// <summary>The colour of the sled chosen from the shop, or null for the plain one.</summary>
    public Raylib_cs.Color? SledColour => Colour(Progress.Sled);

    private Raylib_cs.Color? Colour(string itemId) => Content.Winter.Item(itemId) is { Color.Length: > 0 } item ? Views.Palette.Hex(item.Color) : null;

    /// <summary>False only for automated debug captures, which run without window focus.</summary>
    public bool PauseOnFocusLoss { get; init; } = true;

    /// <summary>The player has turned to something else, so play should pause: the window isn't in front, or on a phone another app was.</summary>
    public bool LostFocus => PauseOnFocusLoss && (BrowserPage.Phone ? BrowserPage.WentAway : !Raylib_cs.Raylib.IsWindowFocused());

    public void SaveSettings() => Save.SaveSettings(Settings);
}
