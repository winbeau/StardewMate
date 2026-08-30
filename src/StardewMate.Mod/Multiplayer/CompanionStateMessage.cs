using StardewMate.Core.Tasks;
using StardewMate.Mod.Persistence;

namespace StardewMate.Mod.Multiplayer;

internal sealed class CompanionStateMessage
{
    public const int CurrentProtocolVersion = 2;

    public int ProtocolVersion { get; set; } = CurrentProtocolVersion;

    public ulong SaveId { get; set; }

    public long StateVersion { get; set; }

    public bool Enabled { get; set; }

    public CompanionMode Mode { get; set; }

    public string Status { get; set; } = string.Empty;

    public string CurrentTask { get; set; } = string.Empty;

    public string? FailureReason { get; set; }

    public string LocationName { get; set; } = string.Empty;

    public float TileX { get; set; }

    public float TileY { get; set; }

    public CompanionAppearanceData Appearance { get; set; } = new();
}
