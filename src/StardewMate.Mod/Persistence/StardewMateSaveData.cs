using StardewMate.Core.Memory;
using StardewMate.Core.Personality;
using StardewMate.Core.Tasks;

namespace StardewMate.Mod.Persistence;

public sealed class StardewMateSaveData
{
    public const int CurrentSchemaVersion = 2;

    public int SchemaVersion { get; set; } = CurrentSchemaVersion;

    public bool HasPrompted { get; set; }

    public bool Enabled { get; set; }

    public string Personality { get; set; } = CompanionPersonality.Default;

    public bool AppearanceConfigured { get; set; }

    public CompanionAppearanceData Appearance { get; set; } = new();

    public CompanionMemoryState Memory { get; set; } = new();

    public CompanionMode CurrentMode { get; set; } = CompanionMode.Follow;

    public CompanionTaskState? CurrentTask { get; set; }
}
