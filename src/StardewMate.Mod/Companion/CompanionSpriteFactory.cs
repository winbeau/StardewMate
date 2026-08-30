using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace StardewMate.Mod.Companion;

/// <summary>Builds an original temporary 16x32 NPC sprite sheet at runtime.</summary>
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

        for (int direction = 0; direction < DirectionRows; direction++)
        {
            for (int frame = 0; frame < FramesPerRow; frame++)
                DrawFrame(pixels, width, frame * FrameWidth, direction * FrameHeight, direction, frame);
        }

        Texture2D texture = new(graphicsDevice, width, height);
        texture.SetData(pixels);
        return texture;
    }

    private static void DrawFrame(
        Color[] pixels,
        int sheetWidth,
        int originX,
        int originY,
        int direction,
        int frame)
    {
        Color outline = new(43, 35, 55);
        Color hair = new(92, 58, 47);
        Color skin = new(224, 167, 124);
        Color shirt = new(42, 126, 125);
        Color scarf = new(232, 173, 62);
        Color trousers = new(64, 72, 99);
        Color boots = new(70, 43, 35);

        Fill(pixels, sheetWidth, originX + 5, originY + 3, 6, 7, outline);
        Fill(pixels, sheetWidth, originX + 6, originY + 4, 4, 5, skin);
        Fill(pixels, sheetWidth, originX + 5, originY + 3, 6, 2, hair);

        if (direction == 2)
            Fill(pixels, sheetWidth, originX + 6, originY + 5, 4, 4, hair);
        else if (direction == 1)
            Set(pixels, sheetWidth, originX + 10, originY + 6, hair);
        else if (direction == 3)
            Set(pixels, sheetWidth, originX + 5, originY + 6, hair);
        else
        {
            Set(pixels, sheetWidth, originX + 7, originY + 6, outline);
            Set(pixels, sheetWidth, originX + 9, originY + 6, outline);
        }

        Fill(pixels, sheetWidth, originX + 4, originY + 10, 8, 11, outline);
        Fill(pixels, sheetWidth, originX + 5, originY + 10, 6, 10, shirt);
        Fill(pixels, sheetWidth, originX + 5, originY + 10, 6, 2, scarf);
        Fill(pixels, sheetWidth, originX + 3, originY + 12, 2, 7, skin);
        Fill(pixels, sheetWidth, originX + 11, originY + 12, 2, 7, skin);

        Fill(pixels, sheetWidth, originX + 5, originY + 20, 6, 7, trousers);
        int stride = frame is 1 ? -1 : frame is 3 ? 1 : 0;
        Fill(pixels, sheetWidth, originX + 5 + stride, originY + 26, 2, 4, boots);
        Fill(pixels, sheetWidth, originX + 9 - stride, originY + 26, 2, 4, boots);
    }

    private static void Fill(
        Color[] pixels,
        int sheetWidth,
        int x,
        int y,
        int width,
        int height,
        Color color)
    {
        for (int drawY = y; drawY < y + height; drawY++)
        {
            for (int drawX = x; drawX < x + width; drawX++)
                Set(pixels, sheetWidth, drawX, drawY, color);
        }
    }

    private static void Set(Color[] pixels, int sheetWidth, int x, int y, Color color)
    {
        pixels[(y * sheetWidth) + x] = color;
    }
}
