namespace StardewMate.Core.Tasks;

public sealed record TaskTransitionResult(
    bool Succeeded,
    CompanionMode Mode,
    string Message,
    string? FailureReason = null);
