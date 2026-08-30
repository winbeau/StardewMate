using StardewModdingAPI;
using StardewModdingAPI.Events;

namespace StardewMate;

/// <summary>The mod entry point.</summary>
public sealed class ModEntry : Mod
{
    /// <inheritdoc />
    public override void Entry(IModHelper helper)
    {
        this.Monitor.Log("StardewMate loaded.", LogLevel.Info);
        helper.Events.GameLoop.SaveLoaded += this.OnSaveLoaded;
    }

    private void OnSaveLoaded(object? sender, SaveLoadedEventArgs e)
    {
        string playerRole = Context.IsMainPlayer ? "host" : "farmhand";
        this.Monitor.Log($"Save loaded as {playerRole}.", LogLevel.Info);
    }
}
