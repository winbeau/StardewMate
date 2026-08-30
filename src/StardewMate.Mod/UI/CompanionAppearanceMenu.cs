using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using StardewValley;
using StardewValley.Menus;
using StardewMate.Mod.Appearance;
using StardewMate.Mod.Companion;
using StardewMate.Mod.Persistence;

namespace StardewMate.Mod.UI;

internal sealed class CompanionAppearanceMenu : IClickableMenu
{
    private const int RowCount = 9;
    private const int RowHeight = 44;

    private static readonly Color[] ColorPalette =
    {
        new(92, 58, 47),
        new(52, 35, 30),
        new(203, 151, 94),
        new(225, 205, 170),
        new(180, 64, 64),
        new(55, 105, 160),
        new(50, 135, 92),
        new(132, 82, 168),
        new(45, 45, 55),
        new(235, 225, 210)
    };

    private readonly Action<CompanionAppearanceData> onConfirmed;
    private readonly ShadowFarmer preview = new();
    private readonly List<int> hairIds;
    private readonly List<string> shirtIds;
    private readonly List<string> pantsIds;
    private readonly List<string> shoeIds = new() { "0", "1", "2", "3", "4", "5", "6" };
    private readonly Rectangle[] leftButtons = new Rectangle[RowCount];
    private readonly Rectangle[] rightButtons = new Rectangle[RowCount];

    private CompanionAppearanceData working;
    private Rectangle panelBounds;
    private Rectangle previewBounds;
    private Rectangle confirmBounds;
    private Rectangle randomizeBounds;

    public CompanionAppearanceMenu(
        CompanionAppearanceData initial,
        Action<CompanionAppearanceData> onConfirmed)
        : base(0, 0, 0, 0, showUpperRightCloseButton: false)
    {
        this.onConfirmed = onConfirmed;
        this.working = initial.Copy();
        this.preview.Name = "StardewMate_preview";
        this.preview.displayName = "StardewMate";
        this.preview.currentLocation = Game1.currentLocation;

        this.hairIds = Farmer.GetAllHairstyleIndices()
            .Distinct()
            .OrderBy(value => value)
            .ToList();
        this.shirtIds = SortStyleIds(DataLoader.Shirts(Game1.content).Keys);
        this.pantsIds = SortStyleIds(DataLoader.Pants(Game1.content).Keys);
        EnsureIncluded(this.hairIds, this.working.Hair);
        EnsureIncluded(this.shirtIds, this.working.Shirt);
        EnsureIncluded(this.pantsIds, this.working.Pants);
        EnsureIncluded(this.shoeIds, this.working.Shoes);

        this.ApplyWorkingAppearance();
        this.UpdateLayout();
    }

    public override bool readyToClose()
    {
        return false;
    }

    public override void gameWindowSizeChanged(Rectangle oldBounds, Rectangle newBounds)
    {
        base.gameWindowSizeChanged(oldBounds, newBounds);
        this.UpdateLayout();
    }

    public override void receiveLeftClick(int x, int y, bool playSound = true)
    {
        if (this.confirmBounds.Contains(x, y))
        {
            Game1.playSound("smallSelect");
            this.onConfirmed(this.working.Copy());
            return;
        }

        if (this.randomizeBounds.Contains(x, y))
        {
            Game1.playSound("drumkit6");
            this.Randomize();
            return;
        }

        for (int row = 0; row < RowCount; row++)
        {
            if (this.leftButtons[row].Contains(x, y))
            {
                Game1.playSound("shwip");
                this.ChangeRow(row, -1);
                return;
            }

            if (this.rightButtons[row].Contains(x, y))
            {
                Game1.playSound("shwip");
                this.ChangeRow(row, 1);
                return;
            }
        }
    }

    public override void receiveKeyPress(Keys key)
    {
        // Appearance setup must be explicitly confirmed so the save never stores a partial edit.
    }

    public override void draw(SpriteBatch b)
    {
        b.Draw(Game1.fadeToBlackRect, Game1.graphics.GraphicsDevice.Viewport.Bounds, Color.Black * 0.62f);
        IClickableMenu.drawTextureBox(
            b,
            Game1.menuTexture,
            new Rectangle(0, 256, 60, 60),
            this.panelBounds.X,
            this.panelBounds.Y,
            this.panelBounds.Width,
            this.panelBounds.Height,
            Color.White,
            1f,
            drawShadow: false);

        Utility.drawTextWithShadow(
            b,
            "创建你的 StardewMate 伙伴",
            Game1.dialogueFont,
            new Vector2(this.panelBounds.X + 28, this.panelBounds.Y + 20),
            new Color(91, 57, 30));

        this.DrawPreview(b);
        this.DrawRows(b);
        this.DrawButton(b, this.randomizeBounds, "随机外观", new Color(238, 211, 169));
        this.DrawButton(b, this.confirmBounds, "确认伙伴", Color.White);
        b.DrawString(
            Game1.smallFont,
            "伙伴使用原版角色外观；确认后会在农舍门外等你。",
            new Vector2(this.panelBounds.X + 28, this.panelBounds.Bottom - 36),
            new Color(120, 82, 46));
        this.drawMouse(b);
    }

    private void UpdateLayout()
    {
        int panelWidth = Math.Min(900, Game1.uiViewport.Width - 48);
        int panelHeight = Math.Min(610, Game1.uiViewport.Height - 48);
        int panelX = (Game1.uiViewport.Width - panelWidth) / 2;
        int panelY = Math.Max(20, (Game1.uiViewport.Height - panelHeight) / 2);
        this.panelBounds = new Rectangle(panelX, panelY, panelWidth, panelHeight);
        this.xPositionOnScreen = panelX;
        this.yPositionOnScreen = panelY;
        this.width = panelWidth;
        this.height = panelHeight;

        this.previewBounds = new Rectangle(panelX + 30, panelY + 88, 250, 390);
        int rowX = this.previewBounds.Right + 34;
        int rowWidth = panelWidth - (rowX - panelX) - 30;
        int rowY = panelY + 82;
        for (int row = 0; row < RowCount; row++)
        {
            int y = rowY + (row * RowHeight);
            this.leftButtons[row] = new Rectangle(rowX + 154, y, 42, 36);
            this.rightButtons[row] = new Rectangle(rowX + rowWidth - 42, y, 42, 36);
        }

        this.randomizeBounds = new Rectangle(panelX + 56, panelY + 490, 196, 50);
        this.confirmBounds = new Rectangle(panelX + panelWidth - 214, panelY + panelHeight - 74, 174, 50);
    }

    private void DrawPreview(SpriteBatch b)
    {
        b.Draw(Game1.fadeToBlackRect, this.previewBounds, new Color(247, 232, 196) * 0.88f);
        this.DrawThinBorder(b, this.previewBounds, new Color(124, 84, 45));
        Vector2 drawPosition = new(
            this.previewBounds.Center.X - 32,
            this.previewBounds.Y + 95);
        this.preview.FarmerRenderer.draw(
            b,
            this.preview,
            this.preview.FarmerSprite.CurrentFrame,
            drawPosition,
            0.9f,
            flip: false);
        string name = "StardewMate";
        Vector2 nameSize = Game1.dialogueFont.MeasureString(name);
        Utility.drawTextWithShadow(
            b,
            name,
            Game1.dialogueFont,
            new Vector2(this.previewBounds.Center.X - (nameSize.X / 2f), this.previewBounds.Bottom - 70),
            new Color(82, 52, 29));
    }

    private void DrawRows(SpriteBatch b)
    {
        string[] labels =
        {
            "体型",
            "肤色",
            "发型",
            "上衣",
            "裤装",
            "配饰",
            "鞋子",
            "发色",
            "裤色"
        };
        string[] values =
        {
            this.working.IsMale ? "类型 A" : "类型 B",
            (this.working.Skin + 1).ToString(),
            this.working.Hair.ToString(),
            this.StylePosition(this.shirtIds, this.working.Shirt),
            this.StylePosition(this.pantsIds, this.working.Pants),
            this.working.Accessory < 0 ? "无" : (this.working.Accessory + 1).ToString(),
            this.StylePosition(this.shoeIds, this.working.Shoes),
            string.Empty,
            string.Empty
        };

        for (int row = 0; row < RowCount; row++)
        {
            int y = this.leftButtons[row].Y;
            int labelX = this.previewBounds.Right + 34;
            b.DrawString(Game1.smallFont, labels[row], new Vector2(labelX, y + 7), new Color(94, 61, 34));
            this.DrawButton(b, this.leftButtons[row], "‹", Color.White);
            this.DrawButton(b, this.rightButtons[row], "›", Color.White);

            int valueLeft = this.leftButtons[row].Right + 8;
            int valueRight = this.rightButtons[row].Left - 8;
            if (row is 7 or 8)
            {
                Color color = row == 7
                    ? CompanionAppearanceService.Unpack(this.working.HairColor)
                    : CompanionAppearanceService.Unpack(this.working.PantsColor);
                Rectangle swatch = new(valueLeft + ((valueRight - valueLeft - 54) / 2), y + 3, 54, 30);
                b.Draw(Game1.fadeToBlackRect, swatch, color);
                this.DrawThinBorder(b, swatch, Color.Black * 0.55f);
            }
            else
            {
                Vector2 valueSize = Game1.smallFont.MeasureString(values[row]);
                b.DrawString(
                    Game1.smallFont,
                    values[row],
                    new Vector2(valueLeft + ((valueRight - valueLeft - valueSize.X) / 2f), y + 7),
                    new Color(67, 45, 27));
            }
        }
    }

    private void ChangeRow(int row, int direction)
    {
        switch (row)
        {
            case 0:
                this.working.IsMale = !this.working.IsMale;
                break;
            case 1:
                this.working.Skin = Wrap(this.working.Skin + direction, 24);
                break;
            case 2:
                this.working.Hair = Cycle(this.hairIds, this.working.Hair, direction);
                break;
            case 3:
                this.working.Shirt = Cycle(this.shirtIds, this.working.Shirt, direction);
                break;
            case 4:
                this.working.Pants = Cycle(this.pantsIds, this.working.Pants, direction);
                break;
            case 5:
                this.working.Accessory = Wrap(this.working.Accessory + 1 + direction, 31) - 1;
                break;
            case 6:
                this.working.Shoes = Cycle(this.shoeIds, this.working.Shoes, direction);
                break;
            case 7:
                this.working.HairColor = CompanionAppearanceService.Pack(
                    CycleColor(CompanionAppearanceService.Unpack(this.working.HairColor), direction));
                break;
            case 8:
                this.working.PantsColor = CompanionAppearanceService.Pack(
                    CycleColor(CompanionAppearanceService.Unpack(this.working.PantsColor), direction));
                break;
        }

        this.ApplyWorkingAppearance();
    }

    private void Randomize()
    {
        this.working.IsMale = Game1.random.Next(2) == 0;
        this.working.Skin = Game1.random.Next(24);
        this.working.Hair = this.hairIds[Game1.random.Next(this.hairIds.Count)];
        this.working.Shirt = this.shirtIds[Game1.random.Next(this.shirtIds.Count)];
        this.working.Pants = this.pantsIds[Game1.random.Next(this.pantsIds.Count)];
        this.working.Accessory = Game1.random.Next(-1, 30);
        this.working.Shoes = this.shoeIds[Game1.random.Next(this.shoeIds.Count)];
        this.working.HairColor = CompanionAppearanceService.Pack(ColorPalette[Game1.random.Next(ColorPalette.Length)]);
        this.working.PantsColor = CompanionAppearanceService.Pack(ColorPalette[Game1.random.Next(ColorPalette.Length)]);
        this.ApplyWorkingAppearance();
    }

    private void ApplyWorkingAppearance()
    {
        CompanionAppearanceService.Apply(this.preview, this.working);
        this.preview.FarmerSprite.faceDirection(2);
    }

    private string StylePosition(List<string> styles, string current)
    {
        int index = styles.IndexOf(current);
        return index < 0 ? current : $"{index + 1}/{styles.Count}";
    }

    private void DrawButton(SpriteBatch b, Rectangle bounds, string label, Color tint)
    {
        bool hovered = bounds.Contains(Game1.getMouseX(), Game1.getMouseY());
        IClickableMenu.drawTextureBox(
            b,
            Game1.menuTexture,
            new Rectangle(0, 256, 60, 60),
            bounds.X,
            bounds.Y,
            bounds.Width,
            bounds.Height,
            hovered ? Color.White : tint,
            1f,
            drawShadow: false);
        Vector2 size = Game1.smallFont.MeasureString(label);
        b.DrawString(
            Game1.smallFont,
            label,
            new Vector2(bounds.X + ((bounds.Width - size.X) / 2f), bounds.Y + ((bounds.Height - size.Y) / 2f)),
            new Color(72, 45, 24));
    }

    private void DrawThinBorder(SpriteBatch b, Rectangle bounds, Color color)
    {
        b.Draw(Game1.fadeToBlackRect, new Rectangle(bounds.X, bounds.Y, bounds.Width, 2), color);
        b.Draw(Game1.fadeToBlackRect, new Rectangle(bounds.X, bounds.Bottom - 2, bounds.Width, 2), color);
        b.Draw(Game1.fadeToBlackRect, new Rectangle(bounds.X, bounds.Y, 2, bounds.Height), color);
        b.Draw(Game1.fadeToBlackRect, new Rectangle(bounds.Right - 2, bounds.Y, 2, bounds.Height), color);
    }

    private static List<string> SortStyleIds(IEnumerable<string> ids)
    {
        return ids
            .Distinct(StringComparer.Ordinal)
            .OrderBy(id => int.TryParse(id, out int number) ? number : int.MaxValue)
            .ThenBy(id => id, StringComparer.Ordinal)
            .ToList();
    }

    private static void EnsureIncluded<T>(List<T> values, T value)
    {
        if (!values.Contains(value))
            values.Insert(0, value);
    }

    private static T Cycle<T>(List<T> values, T current, int direction)
    {
        int index = values.IndexOf(current);
        if (index < 0)
            index = 0;
        return values[Wrap(index + direction, values.Count)];
    }

    private static Color CycleColor(Color current, int direction)
    {
        int index = Array.FindIndex(ColorPalette, color => color == current);
        if (index < 0)
            index = 0;
        return ColorPalette[Wrap(index + direction, ColorPalette.Length)];
    }

    private static int Wrap(int value, int count)
    {
        int wrapped = value % count;
        return wrapped < 0 ? wrapped + count : wrapped;
    }
}
