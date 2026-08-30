namespace StardewMate.Core.Activation;

public static class SaveActivationPolicy
{
    public static bool IsPromptEligible(
        bool wasCreatedThisSession,
        int year,
        string? season,
        int dayOfMonth)
    {
        return wasCreatedThisSession
            || (year == 1
                && dayOfMonth == 1
                && string.Equals(season, "spring", StringComparison.OrdinalIgnoreCase));
    }
}
