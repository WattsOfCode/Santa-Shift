using Raylib_cs;
using SantaShift.Core.Content;
using SantaShift.Core.Models;
using SantaShift.Game.Services;

namespace SantaShift.Game.Views.World;

/// <summary>Dresses the player's elf in what it owns and has put on.</summary>
public static class Wardrobe
{
    /// <param name="trying">Something from the shop to show on the elf as well, in place of whatever it wears there. Null for none.</param>
    public static void Dress(ElfFigure figure, GameContent content, PlayerProgress progress, ShopItem? trying = null)
    {
        var shop = content.Winter;
        ShopItem? In(ShopSlot slot) => trying?.Slot == slot ? trying : shop.Item(slot switch
        {
            ShopSlot.Hat => progress.Hat, ShopSlot.Scarf => progress.Scarf, _ => progress.Outfit.GetValueOrDefault(slot.ToString()),
        });
        Color? Of(ShopItem? item) => item is { Color.Length: > 0 } ? Palette.Hex(item.Color) : null;

        // Hats can also come from the unlocks.
        figure.Hat = trying?.Slot != ShopSlot.Hat && content.Unlocks.FirstOrDefault(u => u.Id == progress.Hat && u.Reward == UnlockReward.Hat) is { } won
            ? Palette.Hex(won.Value) : Of(In(ShopSlot.Hat));
        figure.Worn.Clear();
        if (Of(In(ShopSlot.Scarf)) is { } scarf) figure.Worn.Add((AssetLibrary.ScarfModel, scarf, WornOn.Chest));
        foreach (var slot in Pieces)
            foreach (var piece in In(slot)?.Pieces ?? [])
                figure.Worn.Add((AssetLibrary.PropFile(piece.Model), piece.Tint != "" ? Palette.Hex(piece.Tint) : Color.White, piece.On));
    }

    private static readonly ShopSlot[] Pieces = [ShopSlot.Coat, ShopSlot.Back, ShopSlot.Face, ShopSlot.Nose, ShopSlot.Glasses, ShopSlot.Topper];
}
