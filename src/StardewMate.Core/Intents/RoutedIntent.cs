namespace StardewMate.Core.Intents;

public sealed record RoutedIntent(
    CompanionIntentType Type,
    CompanionIntentCategory Category,
    string OriginalText,
    string? Argument = null)
{
    public bool IsRecognized => this.Type != CompanionIntentType.Unknown;

    public static RoutedIntent Unknown(string originalText)
    {
        return new RoutedIntent(
            CompanionIntentType.Unknown,
            CompanionIntentCategory.Unknown,
            originalText);
    }
}
