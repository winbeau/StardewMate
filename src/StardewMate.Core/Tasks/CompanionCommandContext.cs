namespace StardewMate.Core.Tasks;

public sealed record CompanionCommandContext(
    bool Enabled,
    bool IsHost,
    bool HasFishingRod);
