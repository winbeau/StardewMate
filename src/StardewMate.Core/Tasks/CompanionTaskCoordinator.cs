using StardewMate.Core.Intents;

namespace StardewMate.Core.Tasks;

/// <summary>Owns task priority and cancellation without depending on SMAPI.</summary>
public sealed class CompanionTaskCoordinator
{
    public CompanionMode Mode { get; private set; } = CompanionMode.Follow;

    public CompanionTaskState? CurrentTask { get; private set; }

    public TaskTransitionResult ApplyExplicit(
        RoutedIntent intent,
        CompanionCommandContext context,
        int currentDay)
    {
        if (!intent.IsRecognized || intent.Category != CompanionIntentCategory.Action)
            return this.Fail("无法识别为伙伴动作。", "IntentNotAction");

        if (!context.Enabled)
            return this.Fail("StardewMate 伙伴尚未启用。", "CompanionDisabled");

        if (!context.IsHost)
            return this.Fail("仅房主可下达任务。", "HostOnly");

        if (intent.Type == CompanionIntentType.Stop)
            return this.Cancel();

        if (intent.Type == CompanionIntentType.Fish && !context.HasFishingRod)
            return this.Fail("没有可用鱼竿，无法开始钓鱼。", "FishingRodMissing");

        CompanionMode? mode = intent.Type switch
        {
            CompanionIntentType.Follow => CompanionMode.Follow,
            CompanionIntentType.Fish => CompanionMode.Fish,
            _ => null
        };

        if (mode is null)
        {
            return this.Fail(
                "该动作已被白名单识别，但尚未在 v0.1 中开放执行。",
                "NotAvailableInVersion");
        }

        this.CurrentTask = new CompanionTaskState
        {
            Intent = intent.Type,
            Mode = mode.Value,
            Source = CompanionTaskSource.Player,
            Status = CompanionTaskStatus.Running,
            StartedOnDay = currentDay,
            Description = intent.OriginalText
        };
        this.Mode = mode.Value;
        return new TaskTransitionResult(true, this.Mode, BuildStartedMessage(this.Mode));
    }

    public TaskTransitionResult ApplyAutonomous(bool hasFishingRod, int currentDay)
    {
        if (this.CurrentTask is { Source: CompanionTaskSource.Player, Status: CompanionTaskStatus.Running })
            return this.Fail("玩家明确任务优先，未切换自主行为。", "ExplicitTaskHasPriority");

        if (this.Mode == CompanionMode.Stopped)
            return this.Fail("伙伴已被玩家停止。", "PlayerStopped");

        CompanionMode selected = IdleBehaviorSelector.Select(hasFishingRod);
        this.CurrentTask = new CompanionTaskState
        {
            Intent = selected == CompanionMode.Fish
                ? CompanionIntentType.Fish
                : CompanionIntentType.TrashForage,
            Mode = selected,
            Source = CompanionTaskSource.Autonomous,
            Status = CompanionTaskStatus.Running,
            StartedOnDay = currentDay,
            Description = selected == CompanionMode.Fish ? "自主钓鱼" : "自主低风险搜寻"
        };
        this.Mode = selected;
        return new TaskTransitionResult(true, this.Mode, BuildStartedMessage(this.Mode));
    }

    public TaskTransitionResult Cancel()
    {
        if (this.CurrentTask is not null)
            this.CurrentTask.Status = CompanionTaskStatus.Cancelled;

        this.CurrentTask = null;
        this.Mode = CompanionMode.Stopped;
        return new TaskTransitionResult(true, this.Mode, "当前任务已停止。");
    }

    public void Restore(CompanionMode mode, CompanionTaskState? currentTask)
    {
        this.Mode = mode;
        this.CurrentTask = currentTask;
    }

    private TaskTransitionResult Fail(string message, string reason)
    {
        return new TaskTransitionResult(false, this.Mode, message, reason);
    }

    private static string BuildStartedMessage(CompanionMode mode)
    {
        return mode switch
        {
            CompanionMode.Follow => "伙伴开始跟随玩家。",
            CompanionMode.Fish => "伙伴已切换到 Fish 状态。",
            CompanionMode.TrashForage => "伙伴已切换到 TrashForage 状态。",
            _ => "伙伴状态已更新。"
        };
    }
}
