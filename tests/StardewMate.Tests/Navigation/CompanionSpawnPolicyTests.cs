using StardewMate.Core.Navigation;

namespace StardewMate.Tests.Navigation;

public sealed class CompanionSpawnPolicyTests
{
    [Theory]
    [InlineData(10, 10, 10, 10)]
    [InlineData(15, 15, 10, 10)]
    [InlineData(5, 10, 10, 10)]
    public void UsesFarmhouseEntryWhenPlayerIsInBedArea(
        int playerX,
        int playerY,
        int bedX,
        int bedY)
    {
        Assert.True(CompanionSpawnPolicy.ShouldUseFarmhouseEntry(
            playerX,
            playerY,
            bedX,
            bedY));
    }

    [Theory]
    [InlineData(16, 10, 10, 10)]
    [InlineData(10, 16, 10, 10)]
    [InlineData(3, 3, 10, 10)]
    public void AllowsNormalFollowOutsideBedArea(
        int playerX,
        int playerY,
        int bedX,
        int bedY)
    {
        Assert.False(CompanionSpawnPolicy.ShouldUseFarmhouseEntry(
            playerX,
            playerY,
            bedX,
            bedY));
    }
}
