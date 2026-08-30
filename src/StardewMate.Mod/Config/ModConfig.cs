using StardewModdingAPI;

namespace StardewMate.Mod.Config;

public sealed class ModConfig
{
    public SButton OpenPhoneKey { get; set; } = SButton.P;

    public int AutonomousDelaySeconds { get; set; } = 15;
}
