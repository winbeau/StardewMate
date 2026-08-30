using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewMate.Core.Activation;
using StardewMate.Core.Intents;
using StardewMate.Core.Knowledge;
using StardewMate.Core.Memory;
using StardewMate.Core.Tasks;
using StardewMate.Mod.Appearance;
using StardewMate.Mod.Companion;
using StardewMate.Mod.Config;
using StardewMate.Mod.Knowledge;
using StardewMate.Mod.Multiplayer;
using StardewMate.Mod.Persistence;
using StardewMate.Mod.UI;

namespace StardewMate.Mod;

public sealed class ModEntry : StardewModdingAPI.Mod
{
    private const string SaveDataKey = "save-data";

    private readonly CommandRouter commandRouter = new();
    private readonly CompanionTaskCoordinator tasks = new();
    private readonly IKnowledgeQueryService knowledge = new LocalKnowledgeQueryService();
    private ModConfig config = new();
    private StardewMateSaveData saveData = new();
    private CompanionController? companion;
    private CompanionRuntimeSnapshot remoteSnapshot = new();
    private CompanionAppearanceData remoteAppearance = new();
    private bool pendingEnablePrompt;
    private bool pendingAppearanceSetup;
    private bool saveCreatedThisSession;
    private long hostStateVersion;
    private long remoteStateVersion = -1;
    private string lastBroadcastSignature = string.Empty;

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
        helper.Events.GameLoop.SaveCreated += this.OnSaveCreated;
        helper.Events.GameLoop.SaveLoaded += this.OnSaveLoaded;
        helper.Events.GameLoop.Saving += this.OnSaving;
        helper.Events.GameLoop.UpdateTicked += this.OnUpdateTicked;
        helper.Events.GameLoop.ReturnedToTitle += this.OnReturnedToTitle;
        helper.Events.Display.RenderedWorld += this.OnRenderedWorld;
        helper.Events.Input.ButtonPressed += this.OnButtonPressed;
        helper.Events.Multiplayer.ModMessageReceived += this.OnModMessageReceived;
        helper.Events.Multiplayer.PeerConnected += this.OnPeerConnected;
    }

    private void OnSaveLoaded(object? sender, SaveLoadedEventArgs e)
    {
        string playerRole = Context.IsMainPlayer ? "host" : "farmhand";
        this.Monitor.Log($"Save loaded as {playerRole}.", LogLevel.Info);

        this.companion?.Cleanup();
        this.pendingEnablePrompt = false;
        this.pendingAppearanceSetup = false;
        this.hostStateVersion = 0;
        this.remoteStateVersion = -1;
        this.remoteSnapshot = new CompanionRuntimeSnapshot
        {
            Status = Context.IsMainPlayer ? "未启用" : "等待房主同步",
            CurrentTask = "无"
        };
        this.remoteAppearance = new CompanionAppearanceData();
        this.companion?.SetAppearance(this.remoteAppearance);
        this.lastBroadcastSignature = string.Empty;

        if (!Context.IsMainPlayer)
            return;

        try
        {
            this.saveData = this.Helper.Data.ReadSaveData<StardewMateSaveData>(SaveDataKey)
                ?? this.CreateDefaultSaveData();
        }
        catch (Exception ex)
        {
            this.Monitor.Log(
                $"Could not read StardewMate save data; using a safe disabled default. {ex.Message}",
                LogLevel.Warn);
            this.saveData = this.CreateDefaultSaveData();
        }

        this.saveData.Memory ??= new CompanionMemoryState();
        this.saveData.Appearance ??= CompanionAppearanceService.FromFarmer(Game1.player);
        if (!this.saveData.AppearanceConfigured)
            this.saveData.Appearance = CompanionAppearanceService.FromFarmer(Game1.player);
        this.companion?.SetAppearance(this.saveData.Appearance);
        this.tasks.Restore(this.saveData.CurrentMode, this.saveData.CurrentTask);

        if (!this.saveData.HasPrompted && IsPromptEligible())
        {
            this.pendingEnablePrompt = true;
            this.saveCreatedThisSession = false;
            this.BroadcastCompanionState();
            return;
        }

        this.saveCreatedThisSession = false;

        if (!this.saveData.HasPrompted)
        {
            this.saveData.HasPrompted = true;
            this.saveData.Enabled = false;
        }

        if (this.saveData.Enabled)
        {
            if (this.saveData.AppearanceConfigured)
                this.companion?.EnsureSpawned();
            else
                this.pendingAppearanceSetup = true;
        }
        this.BroadcastCompanionState();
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

    private void OnSaveCreated(object? sender, SaveCreatedEventArgs e)
    {
        if (Context.IsMainPlayer)
            this.saveCreatedThisSession = true;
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

        if (this.pendingAppearanceSetup
            && Context.IsMainPlayer
            && Context.IsPlayerFree
            && Game1.activeClickableMenu is null
            && !Game1.eventUp)
        {
            this.ShowAppearanceSetup();
        }

        if (Context.IsMainPlayer
            && this.saveData.Enabled
            && this.saveData.AppearanceConfigured)
        {
            this.companion?.Update(Game1.Date.TotalDays);
        }

        if (Context.IsMainPlayer && e.IsMultipleOf(15))
            this.BroadcastCompanionState();
    }

    private void OnRenderedWorld(object? sender, RenderedWorldEventArgs e)
    {
        this.companion?.Draw(e.SpriteBatch, this.IsCompanionEnabled());
    }

    private void OnButtonPressed(object? sender, ButtonPressedEventArgs e)
    {
        if (!Context.IsWorldReady
            || e.Button != this.config.OpenPhoneKey
            || Game1.activeClickableMenu is not null
            || Game1.eventUp)
        {
            return;
        }

        this.Helper.Input.Suppress(e.Button);
        Game1.activeClickableMenu = new StardewMatePhoneMenu(
            this.BuildPhoneHistory(),
            this.GetCurrentSnapshot,
            this.SubmitPhoneInput,
            this.CancelCurrentTask);
        Game1.playSound("bigSelect");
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
        this.pendingAppearanceSetup = false;
        this.saveCreatedThisSession = false;
        this.saveData = new StardewMateSaveData();
        this.remoteSnapshot = new CompanionRuntimeSnapshot();
        this.remoteAppearance = new CompanionAppearanceData();
        this.hostStateVersion = 0;
        this.remoteStateVersion = -1;
        this.lastBroadcastSignature = string.Empty;
        this.tasks.Restore(CompanionMode.Follow, currentTask: null);
    }

    private void OnPeerConnected(object? sender, PeerConnectedEventArgs e)
    {
        if (!Context.IsWorldReady || !Context.IsMainPlayer)
            return;

        this.BroadcastCompanionState(e.Peer.PlayerID);
    }

    private void OnModMessageReceived(object? sender, ModMessageReceivedEventArgs e)
    {
        if (!Context.IsWorldReady
            || Context.IsMainPlayer
            || !string.Equals(e.FromModID, this.ModManifest.UniqueID, StringComparison.Ordinal)
            || !string.Equals(e.Type, CompanionMultiplayerProtocol.StateMessageType, StringComparison.Ordinal)
            || e.FromPlayerID != Game1.MasterPlayer.UniqueMultiplayerID)
        {
            return;
        }

        try
        {
            CompanionStateMessage message = e.ReadAs<CompanionStateMessage>();
            if (!CompanionMultiplayerProtocol.TryValidate(
                    message,
                    Game1.uniqueIDForThisGame,
                    this.remoteStateVersion,
                    out CompanionRuntimeSnapshot snapshot,
                    out CompanionAppearanceData appearance))
            {
                this.Monitor.Log("Rejected invalid or stale companion state from host.", LogLevel.Warn);
                return;
            }

            this.remoteStateVersion = message.StateVersion;
            this.remoteSnapshot = snapshot;
            this.remoteAppearance = appearance;
            this.companion?.SetAppearance(this.remoteAppearance);
        }
        catch (Exception ex)
        {
            this.Monitor.Log($"Failed reading companion state: {ex.Message}", LogLevel.Warn);
        }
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
            this.saveData.Appearance = CompanionAppearanceService.FromFarmer(Game1.player);
            this.saveData.AppearanceConfigured = false;
            this.companion?.SetAppearance(this.saveData.Appearance);
            this.pendingAppearanceSetup = true;
            Game1.addHUDMessage(new HUDMessage("StardewMate 已启用，请先创建伙伴外观。", HUDMessage.newQuest_type));
        }
        else
        {
            Game1.addHUDMessage(new HUDMessage("StardewMate 暂未启用。", HUDMessage.newQuest_type));
        }

        this.BroadcastCompanionState();
    }

    private void ShowAppearanceSetup()
    {
        this.pendingAppearanceSetup = false;
        Game1.activeClickableMenu = new CompanionAppearanceMenu(
            this.saveData.Appearance,
            this.OnAppearanceConfirmed);
        Game1.playSound("bigSelect");
    }

    private void OnAppearanceConfirmed(CompanionAppearanceData appearance)
    {
        this.saveData.Appearance = appearance.Copy();
        this.saveData.AppearanceConfigured = true;
        this.companion?.SetAppearance(this.saveData.Appearance);
        this.companion?.EnsureSpawned();
        this.CaptureRuntimeState();
        this.Helper.Data.WriteSaveData(SaveDataKey, this.saveData);
        this.BroadcastCompanionState();
        Game1.activeClickableMenu = null;
        Game1.addHUDMessage(new HUDMessage("StardewMate 伙伴外观已保存。", HUDMessage.newQuest_type));
    }

    private string SubmitPhoneInput(string input)
    {
        RoutedIntent intent = this.commandRouter.Route(input);
        this.Remember(MemorySpeaker.Player, input);

        string response;
        if (!intent.IsRecognized)
        {
            response = "我没有把这句话映射到安全白名单。可试试：跟着我、去钓鱼、停下、今天谁生日。";
        }
        else if (intent.Category == CompanionIntentCategory.Query)
        {
            response = FormatKnowledgeResult(this.knowledge.Query(intent));
        }
        else
        {
            CompanionCommandContext context = new(
                this.IsCompanionEnabled(),
                Context.IsMainPlayer,
                this.companion?.HasFishingRod ?? false);
            TaskTransitionResult result = this.tasks.ApplyExplicit(intent, context, Game1.Date.TotalDays);
            response = result.Message;
            if (result.Succeeded)
            {
                this.companion?.OnTaskChanged();
                this.CaptureRuntimeState();
                this.BroadcastCompanionState();
            }
        }

        this.Remember(MemorySpeaker.Companion, response);
        return response;
    }

    private string CancelCurrentTask()
    {
        return this.SubmitPhoneInput("停下");
    }

    private CompanionRuntimeSnapshot GetCurrentSnapshot()
    {
        if (!Context.IsMainPlayer)
        {
            return new CompanionRuntimeSnapshot
            {
                Enabled = this.remoteSnapshot.Enabled,
                Mode = this.remoteSnapshot.Mode,
                Status = this.remoteSnapshot.Status + " · 仅房主可下达任务",
                CurrentTask = this.remoteSnapshot.CurrentTask,
                FailureReason = this.remoteSnapshot.FailureReason,
                LocationName = this.remoteSnapshot.LocationName,
                TileX = this.remoteSnapshot.TileX,
                TileY = this.remoteSnapshot.TileY
            };
        }

        return this.companion?.GetSnapshot(this.saveData.Enabled)
            ?? new CompanionRuntimeSnapshot
            {
                Enabled = this.saveData.Enabled,
                Mode = this.saveData.Enabled ? this.tasks.Mode : CompanionMode.Disabled,
                Status = this.saveData.Enabled ? "等待伙伴生成" : "未启用",
                CurrentTask = this.tasks.CurrentTask?.Description ?? "无"
            };
    }

    private IEnumerable<PhoneLine> BuildPhoneHistory()
    {
        if (!Context.IsMainPlayer)
            return Array.Empty<PhoneLine>();

        return this.saveData.Memory.ShortTerm
            .Where(entry => !string.IsNullOrWhiteSpace(entry.Content))
            .Select(entry => new PhoneLine(
                entry.Speaker switch
                {
                    MemorySpeaker.Player => PhoneLineKind.Player,
                    MemorySpeaker.Companion => PhoneLineKind.Companion,
                    _ => PhoneLineKind.System
                },
                entry.Content));
    }

    private void Remember(MemorySpeaker speaker, string content)
    {
        if (!Context.IsMainPlayer || string.IsNullOrWhiteSpace(content))
            return;

        this.saveData.Memory.Add(new MemoryEntry
        {
            Layer = MemoryLayer.ShortTerm,
            Speaker = speaker,
            Day = Game1.Date.TotalDays,
            Content = content.Trim(),
            Importance = speaker == MemorySpeaker.Player ? 0.55 : 0.4
        });
    }

    private void BroadcastCompanionState(long? playerId = null)
    {
        if (!Context.IsWorldReady || !Context.IsMainPlayer)
            return;

        CompanionRuntimeSnapshot snapshot = this.GetCurrentSnapshot();
        string signature = CompanionMultiplayerProtocol.Signature(snapshot, this.saveData.Appearance);
        if (playerId is null && string.Equals(signature, this.lastBroadcastSignature, StringComparison.Ordinal))
            return;

        this.hostStateVersion++;
        CompanionStateMessage message = CompanionMultiplayerProtocol.Create(
            Game1.uniqueIDForThisGame,
            this.hostStateVersion,
            snapshot,
            this.saveData.Appearance);
        if (playerId.HasValue)
        {
            this.Helper.Multiplayer.SendMessage(
                message,
                CompanionMultiplayerProtocol.StateMessageType,
                modIDs: new[] { this.ModManifest.UniqueID },
                playerIDs: new[] { playerId.Value });
        }
        else
        {
            this.Helper.Multiplayer.SendMessage(
                message,
                CompanionMultiplayerProtocol.StateMessageType,
                modIDs: new[] { this.ModManifest.UniqueID });
        }

        this.lastBroadcastSignature = signature;
    }

    private bool IsCompanionEnabled()
    {
        return Context.IsMainPlayer ? this.saveData.Enabled : this.remoteSnapshot.Enabled;
    }

    private void CaptureRuntimeState()
    {
        this.saveData.SchemaVersion = StardewMateSaveData.CurrentSchemaVersion;
        this.saveData.CurrentMode = this.tasks.Mode;
        this.saveData.CurrentTask = this.tasks.CurrentTask;
    }

    private StardewMateSaveData CreateDefaultSaveData()
    {
        bool isEligibleForPrompt = IsPromptEligible();
        return new StardewMateSaveData
        {
            HasPrompted = !isEligibleForPrompt,
            Enabled = false,
            CurrentMode = CompanionMode.Follow
        };
    }

    private static string FormatKnowledgeResult(KnowledgeQueryResult result)
    {
        if (!result.Succeeded)
            return result.FailureReason ?? "当前没有可靠的本地答案。";

        return result.Lines.Count == 0
            ? result.Title
            : $"{result.Title}：{string.Join("\n", result.Lines)}";
    }

    private bool IsPromptEligible()
    {
        return SaveActivationPolicy.IsPromptEligible(
            this.saveCreatedThisSession,
            Game1.year,
            Game1.currentSeason,
            Game1.dayOfMonth);
    }
}
