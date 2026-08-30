using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewMate.Core.Tasks;
using StardewMate.Mod.Companion;
using StardewMate.Mod.Config;
using StardewMate.Mod.Persistence;

namespace StardewMate.Mod;

public sealed class ModEntry : StardewModdingAPI.Mod
{
    private const string SaveDataKey = "stardewmate/save-data";

    private readonly CompanionTaskCoordinator tasks = new();
    private ModConfig config = new();
    private StardewMateSaveData saveData = new();
    private CompanionController? companion;
    private bool pendingEnablePrompt;

    public override void Entry(IModHelper helper)
    {
        this.config = helper.ReadConfig<ModConfig>();
        this.companion = new CompanionController(
            helper,
            this.Monitor,
            this.tasks,
            this.config.AutonomousDelaySeconds);

        this.Monitor.Log("StardewMate loaded.", LogLevel.Info);
        helper.Events.Content.AssetRequested += this.OnAssetRequested;
        helper.Events.GameLoop.SaveLoaded += this.OnSaveLoaded;
        helper.Events.GameLoop.Saving += this.OnSaving;
        helper.Events.GameLoop.UpdateTicked += this.OnUpdateTicked;
        helper.Events.GameLoop.ReturnedToTitle += this.OnReturnedToTitle;
    }

    private void OnSaveLoaded(object? sender, SaveLoadedEventArgs e)
    {
        string playerRole = Context.IsMainPlayer ? "host" : "farmhand";
        this.Monitor.Log($"Save loaded as {playerRole}.", LogLevel.Info);

        this.companion?.Cleanup();
        this.pendingEnablePrompt = false;

        if (!Context.IsMainPlayer)
            return;

        this.saveData = this.Helper.Data.ReadSaveData<StardewMateSaveData>(SaveDataKey)
            ?? this.CreateDefaultSaveData();
        this.tasks.Restore(this.saveData.CurrentMode, this.saveData.CurrentTask);

        if (!this.saveData.HasPrompted && IsBrandNewSave())
        {
            this.pendingEnablePrompt = true;
            return;
        }

        if (!this.saveData.HasPrompted)
        {
            this.saveData.HasPrompted = true;
            this.saveData.Enabled = false;
        }

        if (this.saveData.Enabled)
            this.companion?.EnsureSpawned();
    }

    private void OnAssetRequested(object? sender, AssetRequestedEventArgs e)
    {
        if (e.NameWithoutLocale.IsEquivalentTo(CompanionSpriteFactory.AssetName))
        {
            e.LoadFrom(
                () => CompanionSpriteFactory.Create(Game1.graphics.GraphicsDevice),
                AssetLoadPriority.Exclusive);
        }
    }

    private void OnUpdateTicked(object? sender, UpdateTickedEventArgs e)
    {
        if (!Context.IsWorldReady)
            return;

        if (this.pendingEnablePrompt
            && Context.IsMainPlayer
            && Context.IsPlayerFree
            && Game1.activeClickableMenu is null
            && !Game1.eventUp)
        {
            this.ShowEnablePrompt();
        }

        if (Context.IsMainPlayer && this.saveData.Enabled)
            this.companion?.Update(Game1.Date.TotalDays);
    }

    private void OnSaving(object? sender, SavingEventArgs e)
    {
        if (!Context.IsMainPlayer)
            return;

        this.CaptureRuntimeState();
        this.Helper.Data.WriteSaveData(SaveDataKey, this.saveData);
    }

    private void OnReturnedToTitle(object? sender, ReturnedToTitleEventArgs e)
    {
        this.companion?.Cleanup();
        this.pendingEnablePrompt = false;
        this.saveData = new StardewMateSaveData();
        this.tasks.Restore(CompanionMode.Follow, currentTask: null);
    }

    private void ShowEnablePrompt()
    {
        this.pendingEnablePrompt = false;
        Response[] responses =
        {
            new("enable", "启用"),
            new("later", "暂不开启")
        };
        Game1.currentLocation.createQuestionDialogue(
            "启用 StardewMate 伙伴？",
            responses,
            this.OnEnablePromptAnswered);
    }

    private void OnEnablePromptAnswered(Farmer who, string answer)
    {
        this.saveData.HasPrompted = true;
        this.saveData.Enabled = string.Equals(answer, "enable", StringComparison.Ordinal);
        this.tasks.Restore(CompanionMode.Follow, currentTask: null);
        this.CaptureRuntimeState();
        this.Helper.Data.WriteSaveData(SaveDataKey, this.saveData);

        if (this.saveData.Enabled)
        {
            this.companion?.EnsureSpawned();
            Game1.addHUDMessage(new HUDMessage("StardewMate 伙伴已启用。", HUDMessage.newQuest_type));
        }
        else
        {
            Game1.addHUDMessage(new HUDMessage("StardewMate 暂未启用。", HUDMessage.newQuest_type));
        }
    }

    private void CaptureRuntimeState()
    {
        this.saveData.SchemaVersion = StardewMateSaveData.CurrentSchemaVersion;
        this.saveData.CurrentMode = this.tasks.Mode;
        this.saveData.CurrentTask = this.tasks.CurrentTask;
    }

    private StardewMateSaveData CreateDefaultSaveData()
    {
        bool isNew = IsBrandNewSave();
        return new StardewMateSaveData
        {
            HasPrompted = !isNew,
            Enabled = false,
            CurrentMode = CompanionMode.Follow
        };
    }

    private static bool IsBrandNewSave()
    {
        return Game1.Date.TotalDays == 0;
    }
}
