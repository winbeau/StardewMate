using StardewMate.Core.Activation;

namespace StardewMate.Tests.Activation;

public sealed class SaveActivationPolicyTests
{
    [Fact]
    public void NewlyCreatedSaveIsEligibleEvenIfCalendarHasAdvanced()
    {
        Assert.True(SaveActivationPolicy.IsPromptEligible(
            wasCreatedThisSession: true,
            year: 1,
            season: "spring",
            dayOfMonth: 2));
    }

    [Fact]
    public void FirstFarmDayIsEligibleAfterReloadWhenNoModDataWasWritten()
    {
        Assert.True(SaveActivationPolicy.IsPromptEligible(
            wasCreatedThisSession: false,
            year: 1,
            season: "spring",
            dayOfMonth: 1));
    }

    [Theory]
    [InlineData(1, "spring", 2)]
    [InlineData(1, "summer", 1)]
    [InlineData(2, "spring", 1)]
    public void ExistingSaveOutsideFirstFarmDayIsNotEligible(
        int year,
        string season,
        int dayOfMonth)
    {
        Assert.False(SaveActivationPolicy.IsPromptEligible(
            wasCreatedThisSession: false,
            year,
            season,
            dayOfMonth));
    }
}
