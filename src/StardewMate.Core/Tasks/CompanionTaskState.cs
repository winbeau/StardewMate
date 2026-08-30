using StardewMate.Core.Intents;

namespace StardewMate.Core.Tasks;

public sealed class CompanionTaskState
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");

    public CompanionIntentType Intent { get; set; }

    public CompanionMode Mode { get; set; }

    public CompanionTaskSource Source { get; set; }

    public CompanionTaskStatus Status { get; set; } = CompanionTaskStatus.Running;

    public int StartedOnDay { get; set; }

    public string Description { get; set; } = string.Empty;

    public string? FailureReason { get; set; }
}
