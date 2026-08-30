using StardewMate.Core.Tasks;

namespace StardewMate.Mod.Companion;

public sealed class CompanionRuntimeSnapshot
{
    public bool Enabled { get; set; }

    public CompanionMode Mode { get; set; } = CompanionMode.Disabled;

    public string Status { get; set; } = "未启用";

    public string CurrentTask { get; set; } = "无";

    public string? FailureReason { get; set; }

    public string LocationName { get; set; } = string.Empty;

    public float TileX { get; set; }

    public float TileY { get; set; }
}
