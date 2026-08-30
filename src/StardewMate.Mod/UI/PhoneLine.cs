namespace StardewMate.Mod.UI;

internal enum PhoneLineKind
{
    System,
    Player,
    Companion
}

internal sealed record PhoneLine(PhoneLineKind Kind, string Text);
