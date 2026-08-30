using StardewMate.Core.Intents;
using StardewMate.Core.Tasks;

namespace StardewMate.Tests.Tasks;

public sealed class CompanionTaskCoordinatorTests
{
    private static readonly CompanionCommandContext HostWithRod = new(true, true, true);

    [Fact]
    public void ExplicitCommandOverridesAutonomousTask()
    {
        CompanionTaskCoordinator coordinator = new();
        coordinator.ApplyAutonomous(hasFishingRod: false, currentDay: 1);

        TaskTransitionResult result = coordinator.ApplyExplicit(
            Action(CompanionIntentType.Follow, "跟着我"),
            HostWithRod,
            currentDay: 1);

        Assert.True(result.Succeeded);
        Assert.Equal(CompanionMode.Follow, coordinator.Mode);
        Assert.Equal(CompanionTaskSource.Player, coordinator.CurrentTask?.Source);
    }

    [Fact]
    public void AutonomousTaskCannotOverrideExplicitTask()
    {
        CompanionTaskCoordinator coordinator = new();
        coordinator.ApplyExplicit(Action(CompanionIntentType.Fish, "去钓鱼"), HostWithRod, 1);

        TaskTransitionResult result = coordinator.ApplyAutonomous(hasFishingRod: false, currentDay: 1);

        Assert.False(result.Succeeded);
        Assert.Equal("ExplicitTaskHasPriority", result.FailureReason);
        Assert.Equal(CompanionMode.Fish, coordinator.Mode);
    }

    [Fact]
    public void StopCancelsCurrentTask()
    {
        CompanionTaskCoordinator coordinator = new();
        coordinator.ApplyExplicit(Action(CompanionIntentType.Fish, "去钓鱼"), HostWithRod, 1);

        TaskTransitionResult result = coordinator.ApplyExplicit(
            Action(CompanionIntentType.Stop, "停下"),
            HostWithRod,
            1);

        Assert.True(result.Succeeded);
        Assert.Equal(CompanionMode.Stopped, coordinator.Mode);
        Assert.Null(coordinator.CurrentTask);
    }

    [Theory]
    [InlineData(true, CompanionMode.Fish)]
    [InlineData(false, CompanionMode.TrashForage)]
    public void IdleSelectionDependsOnFishingRod(bool hasRod, CompanionMode expected)
    {
        CompanionTaskCoordinator coordinator = new();

        coordinator.ApplyAutonomous(hasRod, currentDay: 1);

        Assert.Equal(expected, coordinator.Mode);
    }

    [Fact]
    public void AutonomousTaskAdaptsWhenFishingRodAvailabilityChanges()
    {
        CompanionTaskCoordinator coordinator = new();
        coordinator.ApplyAutonomous(hasFishingRod: true, currentDay: 1);

        TaskTransitionResult result = coordinator.ApplyAutonomous(
            hasFishingRod: false,
            currentDay: 1);

        Assert.True(result.Succeeded);
        Assert.Equal(CompanionMode.TrashForage, coordinator.Mode);
        Assert.Equal(CompanionTaskSource.Autonomous, coordinator.CurrentTask?.Source);
    }

    [Fact]
    public void FishFailsClosedWithoutFishingRod()
    {
        CompanionTaskCoordinator coordinator = new();

        TaskTransitionResult result = coordinator.ApplyExplicit(
            Action(CompanionIntentType.Fish, "去钓鱼"),
            new CompanionCommandContext(true, true, false),
            1);

        Assert.False(result.Succeeded);
        Assert.Equal("FishingRodMissing", result.FailureReason);
        Assert.Equal(CompanionMode.Follow, coordinator.Mode);
    }

    [Fact]
    public void FarmhandCannotAssignTasks()
    {
        CompanionTaskCoordinator coordinator = new();

        TaskTransitionResult result = coordinator.ApplyExplicit(
            Action(CompanionIntentType.Follow, "跟着我"),
            new CompanionCommandContext(true, false, true),
            1);

        Assert.False(result.Succeeded);
        Assert.Equal("HostOnly", result.FailureReason);
    }

    private static RoutedIntent Action(CompanionIntentType type, string text)
    {
        return new RoutedIntent(type, CompanionIntentCategory.Action, text);
    }
}
