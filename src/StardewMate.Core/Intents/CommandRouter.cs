namespace StardewMate.Core.Intents;

/// <summary>Maps player text to a closed, deterministic intent whitelist.</summary>
public sealed class CommandRouter
{
    public RoutedIntent Route(string? input)
    {
        string original = input?.Trim() ?? string.Empty;
        if (original.Length == 0)
            return RoutedIntent.Unknown(original);

        string normalized = Normalize(original);

        if (Matches(normalized, "停下", "停止", "取消任务", "别做了"))
            return Action(CompanionIntentType.Stop, original);

        if (normalized.Contains("社区中心", StringComparison.Ordinal)
            && (normalized.Contains("缺", StringComparison.Ordinal)
                || normalized.Contains("还要", StringComparison.Ordinal)))
        {
            return Query(CompanionIntentType.QueryCommunityCenter, original);
        }

        if (Matches(normalized, "今天谁生日", "今天的生日", "今日生日"))
            return Query(CompanionIntentType.QueryBirthday, original);

        int giftTasteIndex = normalized.IndexOf("喜欢什么", StringComparison.Ordinal);
        if (giftTasteIndex > 0)
        {
            string name = original[..giftTasteIndex]
                .Replace("请问", string.Empty, StringComparison.Ordinal)
                .Trim(' ', '，', ',', '。', '.', '？', '?');
            return Query(CompanionIntentType.QueryGiftTaste, original, name);
        }

        if (Matches(normalized, "跟着我", "跟随我", "回来", "来找我"))
            return Action(CompanionIntentType.Follow, original);

        if (Matches(normalized, "去钓鱼", "开始钓鱼", "钓鱼"))
            return Action(CompanionIntentType.Fish, original);

        if (Matches(normalized, "去浇水", "开始浇水", "浇水"))
            return Action(CompanionIntentType.WaterCrops, original);

        if (Matches(normalized, "收菜", "收获作物", "去收获"))
            return Action(CompanionIntentType.HarvestCrops, original);

        if (Matches(normalized, "把东西放进箱子", "放进箱子", "整理箱子"))
            return Action(CompanionIntentType.StoreItems, original);

        return RoutedIntent.Unknown(original);
    }

    private static RoutedIntent Action(CompanionIntentType type, string original)
    {
        return new RoutedIntent(type, CompanionIntentCategory.Action, original);
    }

    private static RoutedIntent Query(
        CompanionIntentType type,
        string original,
        string? argument = null)
    {
        return new RoutedIntent(type, CompanionIntentCategory.Query, original, argument);
    }

    private static bool Matches(string normalized, params string[] options)
    {
        return options.Any(option => string.Equals(normalized, option, StringComparison.Ordinal));
    }

    private static string Normalize(string input)
    {
        return input.Trim()
            .ToLowerInvariant()
            .Trim(' ', '，', ',', '。', '.', '！', '!', '？', '?');
    }
}
