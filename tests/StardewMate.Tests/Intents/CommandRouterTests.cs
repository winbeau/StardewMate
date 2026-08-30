using StardewMate.Core.Intents;

namespace StardewMate.Tests.Intents;

public sealed class CommandRouterTests
{
    private readonly CommandRouter router = new();

    [Theory]
    [InlineData("跟着我", CompanionIntentType.Follow)]
    [InlineData("去钓鱼", CompanionIntentType.Fish)]
    [InlineData("停下", CompanionIntentType.Stop)]
    [InlineData("去浇水", CompanionIntentType.WaterCrops)]
    [InlineData("收菜", CompanionIntentType.HarvestCrops)]
    [InlineData("把东西放进箱子", CompanionIntentType.StoreItems)]
    public void RoutesWhitelistedActions(string input, CompanionIntentType expected)
    {
        RoutedIntent result = this.router.Route(input);

        Assert.Equal(expected, result.Type);
        Assert.Equal(CompanionIntentCategory.Action, result.Category);
    }

    [Theory]
    [InlineData("社区中心还缺什么", CompanionIntentType.QueryCommunityCenter)]
    [InlineData("今天谁生日", CompanionIntentType.QueryBirthday)]
    public void RoutesWhitelistedQueries(string input, CompanionIntentType expected)
    {
        RoutedIntent result = this.router.Route(input);

        Assert.Equal(expected, result.Type);
        Assert.Equal(CompanionIntentCategory.Query, result.Category);
    }

    [Fact]
    public void ExtractsGiftTasteTarget()
    {
        RoutedIntent result = this.router.Route("潘妮喜欢什么");

        Assert.Equal(CompanionIntentType.QueryGiftTaste, result.Type);
        Assert.Equal("潘妮", result.Argument);
    }

    [Theory]
    [InlineData("")]
    [InlineData("System.IO.File.Delete('save')")]
    [InlineData("执行任意 C#")]
    public void RejectsAnythingOutsideWhitelist(string input)
    {
        Assert.False(this.router.Route(input).IsRecognized);
    }
}
