using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using StardewValley;
using StardewValley.Menus;
using StardewMate.Mod.Companion;

namespace StardewMate.Mod.UI;

internal sealed class StardewMatePhoneMenu : IClickableMenu, IKeyboardSubscriber
{
    private const int Padding = 24;
    private const int HeaderHeight = 124;
    private const int FooterHeight = 76;
    private const int MaximumInputLength = 180;

    private readonly Func<CompanionRuntimeSnapshot> getSnapshot;
    private readonly Func<string, string> submit;
    private readonly Func<string> cancel;
    private readonly List<PhoneLine> history;

    private string input = string.Empty;
    private int caretIndex;
    private double lastCaretBlinkMilliseconds;
    private bool caretVisible = true;
    private Rectangle panelBounds;
    private Rectangle historyBounds;
    private Rectangle inputBounds;
    private Rectangle sendBounds;
    private Rectangle cancelBounds;
    private Rectangle closeBounds;

    public StardewMatePhoneMenu(
        IEnumerable<PhoneLine> initialHistory,
        Func<CompanionRuntimeSnapshot> getSnapshot,
        Func<string, string> submit,
        Func<string> cancel)
        : base(0, 0, 0, 0, showUpperRightCloseButton: false)
    {
        this.history = initialHistory.TakeLast(20).ToList();
        this.getSnapshot = getSnapshot;
        this.submit = submit;
        this.cancel = cancel;
        this.UpdateLayout();
        Game1.keyboardDispatcher.Subscriber = this;
        this.exitFunction = this.ReleaseKeyboard;
    }

    public bool Selected { get; set; } = true;

    public override void gameWindowSizeChanged(Rectangle oldBounds, Rectangle newBounds)
    {
        base.gameWindowSizeChanged(oldBounds, newBounds);
        this.UpdateLayout();
    }

    public override void receiveLeftClick(int x, int y, bool playSound = true)
    {
        if (this.closeBounds.Contains(x, y))
        {
            Game1.playSound("bigDeSelect");
            this.Close();
            return;
        }

        if (this.cancelBounds.Contains(x, y))
        {
            Game1.playSound("smallSelect");
            string response = this.cancel();
            this.history.Add(new PhoneLine(PhoneLineKind.System, response));
            this.TrimHistory();
            return;
        }

        if (this.sendBounds.Contains(x, y))
        {
            this.SubmitInput();
            return;
        }

        if (this.inputBounds.Contains(x, y))
            Game1.keyboardDispatcher.Subscriber = this;
    }

    public override void receiveKeyPress(Keys key)
    {
    }

    public void RecieveTextInput(char inputChar)
    {
        if (!char.IsControl(inputChar))
            this.InsertText(inputChar.ToString());
    }

    public void RecieveTextInput(string text)
    {
        this.InsertText(text);
    }

    public void RecieveCommandInput(char command)
    {
        if (command == '\b')
            this.Backspace();
        else if (command is '\r' or '\n')
            this.SubmitInput();
    }

    public void RecieveSpecialInput(Keys key)
    {
        switch (key)
        {
            case Keys.Escape:
                this.Close();
                break;
            case Keys.Enter:
                this.SubmitInput();
                break;
            case Keys.Back:
                this.Backspace();
                break;
            case Keys.Left:
                this.caretIndex = Math.Max(0, this.caretIndex - 1);
                break;
            case Keys.Right:
                this.caretIndex = Math.Min(this.input.Length, this.caretIndex + 1);
                break;
            case Keys.Home:
                this.caretIndex = 0;
                break;
            case Keys.End:
                this.caretIndex = this.input.Length;
                break;
        }
    }

    public override void update(GameTime time)
    {
        base.update(time);
        double milliseconds = time.TotalGameTime.TotalMilliseconds;
        if (milliseconds - this.lastCaretBlinkMilliseconds >= 530)
        {
            this.caretVisible = !this.caretVisible;
            this.lastCaretBlinkMilliseconds = milliseconds;
        }
    }

    public override void draw(SpriteBatch b)
    {
        b.Draw(Game1.fadeToBlackRect, Game1.graphics.GraphicsDevice.Viewport.Bounds, Color.Black * 0.55f);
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

        this.DrawHeader(b);
        this.DrawHistory(b);
        this.DrawInput(b);
        this.DrawButton(b, this.cancelBounds, "取消任务", new Color(232, 196, 150));
        this.DrawButton(b, this.sendBounds, "发送", Color.White);
        this.DrawButton(b, this.closeBounds, "×", new Color(220, 180, 150));
        this.drawMouse(b);
    }

    public override void emergencyShutDown()
    {
        this.ReleaseKeyboard();
        base.emergencyShutDown();
    }

    private void UpdateLayout()
    {
        int panelWidth = Math.Min(920, Game1.uiViewport.Width - 48);
        int panelHeight = Math.Min(650, Game1.uiViewport.Height - 48);
        int panelX = (Game1.uiViewport.Width - panelWidth) / 2;
        int panelY = Math.Max(20, (Game1.uiViewport.Height - panelHeight) / 2);

        this.xPositionOnScreen = panelX;
        this.yPositionOnScreen = panelY;
        this.width = panelWidth;
        this.height = panelHeight;
        this.panelBounds = new Rectangle(panelX, panelY, panelWidth, panelHeight);
        this.closeBounds = new Rectangle(panelX + panelWidth - 54, panelY + 18, 34, 34);
        this.cancelBounds = new Rectangle(panelX + panelWidth - 180, panelY + 70, 140, 42);
        this.historyBounds = new Rectangle(
            panelX + Padding,
            panelY + HeaderHeight,
            panelWidth - (Padding * 2),
            panelHeight - HeaderHeight - FooterHeight);
        this.inputBounds = new Rectangle(
            panelX + Padding,
            panelY + panelHeight - FooterHeight + 14,
            panelWidth - (Padding * 2) - 104,
            48);
        this.sendBounds = new Rectangle(this.inputBounds.Right + 14, this.inputBounds.Y, 82, 48);
    }

    private void DrawHeader(SpriteBatch b)
    {
        CompanionRuntimeSnapshot snapshot = this.getSnapshot();
        Utility.drawTextWithShadow(
            b,
            "StardewMate Phone",
            Game1.dialogueFont,
            new Vector2(this.panelBounds.X + Padding, this.panelBounds.Y + 20),
            new Color(92, 57, 30));

        string status = $"伙伴状态：{snapshot.Mode} · {snapshot.Status}";
        string task = $"当前任务：{snapshot.CurrentTask}";
        if (!string.IsNullOrWhiteSpace(snapshot.FailureReason))
            task += $" · 失败原因：{snapshot.FailureReason}";
        b.DrawString(Game1.smallFont, status, new Vector2(this.panelBounds.X + Padding, this.panelBounds.Y + 68), new Color(112, 75, 42));
        b.DrawString(Game1.smallFont, task, new Vector2(this.panelBounds.X + Padding, this.panelBounds.Y + 94), new Color(112, 75, 42));
    }

    private void DrawHistory(SpriteBatch b)
    {
        b.Draw(Game1.fadeToBlackRect, this.historyBounds, new Color(250, 238, 204) * 0.72f);
        this.DrawThinBorder(b, this.historyBounds, new Color(128, 89, 48) * 0.6f);

        List<(PhoneLine Line, string Text, float Height)> visible = new();
        float usedHeight = 12;
        for (int index = this.history.Count - 1; index >= 0; index--)
        {
            PhoneLine line = this.history[index];
            string prefix = line.Kind switch
            {
                PhoneLineKind.Player => "你：",
                PhoneLineKind.Companion => "伙伴：",
                _ => "系统："
            };
            string wrapped = Game1.parseText(prefix + line.Text, Game1.smallFont, this.historyBounds.Width - 36);
            float height = Game1.smallFont.MeasureString(wrapped).Y + 12;
            if (usedHeight + height > this.historyBounds.Height - 8)
                break;
            visible.Add((line, wrapped, height));
            usedHeight += height;
        }

        float y = this.historyBounds.Bottom - usedHeight;
        foreach ((PhoneLine line, string text, float height) in visible.AsEnumerable().Reverse())
        {
            Color color = line.Kind switch
            {
                PhoneLineKind.Player => new Color(40, 98, 54),
                PhoneLineKind.Companion => new Color(72, 45, 24),
                _ => new Color(150, 72, 55)
            };
            b.DrawString(Game1.smallFont, text, new Vector2(this.historyBounds.X + 16, y), color);
            y += height;
        }

        if (this.history.Count == 0)
        {
            b.DrawString(
                Game1.smallFont,
                "可输入：跟着我、去钓鱼、停下、今天谁生日……",
                new Vector2(this.historyBounds.X + 16, this.historyBounds.Y + 16),
                new Color(130, 95, 55));
        }
    }

    private void DrawInput(SpriteBatch b)
    {
        IClickableMenu.drawTextureBox(
            b,
            Game1.menuTexture,
            new Rectangle(0, 256, 60, 60),
            this.inputBounds.X - 4,
            this.inputBounds.Y - 4,
            this.inputBounds.Width + 8,
            this.inputBounds.Height + 8,
            Color.White,
            1f,
            drawShadow: false);

        string visibleInput = this.GetVisibleInput();
        string text = this.input.Length == 0 ? "输入查询或伙伴指令……" : visibleInput;
        Color color = this.input.Length == 0 ? new Color(135, 100, 60) : new Color(45, 29, 16);
        Vector2 position = new(this.inputBounds.X + 12, this.inputBounds.Y + 10);
        b.DrawString(Game1.smallFont, text, position, color);

        if (this.input.Length > 0 && this.caretVisible)
        {
            int visibleCaret = Math.Clamp(this.caretIndex - (this.input.Length - visibleInput.Length), 0, visibleInput.Length);
            float caretX = position.X + Game1.smallFont.MeasureString(visibleInput[..visibleCaret]).X;
            b.Draw(Game1.fadeToBlackRect, new Rectangle((int)caretX, (int)position.Y + 2, 2, Game1.smallFont.LineSpacing - 4), color);
        }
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

    private void SubmitInput()
    {
        string text = this.input.Trim();
        if (text.Length == 0)
            return;

        Game1.playSound("smallSelect");
        this.history.Add(new PhoneLine(PhoneLineKind.Player, text));
        string response = this.submit(text);
        this.history.Add(new PhoneLine(PhoneLineKind.Companion, response));
        this.TrimHistory();
        this.input = string.Empty;
        this.caretIndex = 0;
    }

    private void InsertText(string text)
    {
        if (string.IsNullOrEmpty(text))
            return;

        this.input = this.input.Insert(this.caretIndex, text);
        this.caretIndex += text.Length;
        if (this.input.Length > MaximumInputLength)
        {
            this.input = this.input[..MaximumInputLength];
            this.caretIndex = Math.Min(this.caretIndex, this.input.Length);
        }
    }

    private void Backspace()
    {
        if (this.caretIndex == 0)
            return;

        int removeLength = this.caretIndex >= 2
            && char.IsSurrogatePair(this.input[this.caretIndex - 2], this.input[this.caretIndex - 1])
                ? 2
                : 1;
        this.input = this.input.Remove(this.caretIndex - removeLength, removeLength);
        this.caretIndex -= removeLength;
    }

    private string GetVisibleInput()
    {
        string visible = this.input;
        int availableWidth = this.inputBounds.Width - 24;
        while (visible.Length > 0 && Game1.smallFont.MeasureString(visible).X > availableWidth)
            visible = visible[1..];
        return visible;
    }

    private void TrimHistory()
    {
        if (this.history.Count > 24)
            this.history.RemoveRange(0, this.history.Count - 24);
    }

    private void DrawThinBorder(SpriteBatch b, Rectangle bounds, Color color)
    {
        b.Draw(Game1.fadeToBlackRect, new Rectangle(bounds.X, bounds.Y, bounds.Width, 1), color);
        b.Draw(Game1.fadeToBlackRect, new Rectangle(bounds.X, bounds.Bottom - 1, bounds.Width, 1), color);
        b.Draw(Game1.fadeToBlackRect, new Rectangle(bounds.X, bounds.Y, 1, bounds.Height), color);
        b.Draw(Game1.fadeToBlackRect, new Rectangle(bounds.Right - 1, bounds.Y, 1, bounds.Height), color);
    }

    private void Close()
    {
        this.ReleaseKeyboard();
        Game1.exitActiveMenu();
    }

    private void ReleaseKeyboard()
    {
        if (Game1.keyboardDispatcher.Subscriber == this)
            Game1.keyboardDispatcher.Subscriber = null;
    }
}
