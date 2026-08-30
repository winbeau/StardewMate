using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace StardewMate.Mod.Companion;

/// <summary>Builds a transparent NPC sheet; a Farmer renderer supplies the visible appearance.</summary>
internal static class CompanionSpriteFactory
{
    public const string AssetName = "Characters/StardewMateCompanion";

    private const int FrameWidth = 16;
    private const int FrameHeight = 32;
    private const int FramesPerRow = 4;
    private const int DirectionRows = 4;

    public static Texture2D Create(GraphicsDevice graphicsDevice)
    {
        const int width = FrameWidth * FramesPerRow;
        const int height = FrameHeight * DirectionRows;
        Color[] pixels = Enumerable.Repeat(Color.Transparent, width * height).ToArray();

        Texture2D texture = new(graphicsDevice, width, height);
        texture.SetData(pixels);
        return texture;
    }

}
