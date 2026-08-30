using StardewValley;
using StardewValley.Locations;
using StardewMate.Core.Intents;
using StardewMate.Core.Knowledge;

namespace StardewMate.Mod.Knowledge;

/// <summary>Answers bounded, read-only questions from the current game state.</summary>
internal sealed class LocalKnowledgeQueryService : IKnowledgeQueryService
{
    private const int MaximumGiftCandidates = 2000;
    private const int MaximumGiftResultsPerGroup = 8;
    private const int MaximumBundleLines = 12;

    private static readonly IReadOnlyDictionary<string, string> CategoryNames =
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["-2"] = "任意宝石",
            ["-4"] = "任意鱼",
            ["-5"] = "任意蛋",
            ["-6"] = "任意奶",
            ["-7"] = "任意烹饪成品",
            ["-12"] = "任意矿物",
            ["-15"] = "任意金属资源",
            ["-16"] = "任意建筑资源",
            ["-18"] = "任意动物制品",
            ["-20"] = "任意垃圾",
            ["-26"] = "任意工匠物品",
            ["-27"] = "任意树液",
            ["-28"] = "任意怪物战利品",
            ["-74"] = "任意种子",
            ["-75"] = "任意蔬菜",
            ["-79"] = "任意水果",
            ["-80"] = "任意花"
        };

    public KnowledgeQueryResult Query(RoutedIntent intent)
    {
        if (!ContextReady())
            return KnowledgeQueryResult.Unavailable("本地知识", "当前尚未载入可查询的存档。");

        try
        {
            return intent.Type switch
            {
                CompanionIntentType.QueryBirthday => this.QueryBirthday(),
                CompanionIntentType.QueryGiftTaste => this.QueryGiftTaste(intent.Argument),
                CompanionIntentType.QueryCommunityCenter => this.QueryCommunityCenter(),
                _ => KnowledgeQueryResult.Unavailable("本地知识", "这不是受支持的知识查询。")
            };
        }
        catch (Exception ex)
        {
            return KnowledgeQueryResult.Unavailable(
                "本地知识",
                $"读取游戏数据失败；没有返回未经验证的答案。原因：{ex.GetType().Name}");
        }
    }

    private KnowledgeQueryResult QueryBirthday()
    {
        NPC? npc = Utility.getTodaysBirthdayNPC();
        if (npc is null)
        {
            return new KnowledgeQueryResult(
                true,
                "今日生日",
                new[] { "今天没有可确认的村民生日。" });
        }

        string name = string.IsNullOrWhiteSpace(npc.displayName) ? npc.Name : npc.displayName;
        return new KnowledgeQueryResult(true, "今日生日", new[] { $"今天是 {name} 的生日。" });
    }

    private KnowledgeQueryResult QueryGiftTaste(string? requestedName)
    {
        string name = requestedName?.Trim() ?? string.Empty;
        if (name.Length == 0)
            return KnowledgeQueryResult.Unavailable("礼物喜好", "请提供村民名字，例如“潘妮喜欢什么”。");

        NPC? npc = Utility.getAllCharacters().FirstOrDefault(candidate =>
            string.Equals(candidate.Name, name, StringComparison.OrdinalIgnoreCase)
            || string.Equals(candidate.displayName, name, StringComparison.CurrentCultureIgnoreCase));
        if (npc is null)
            return KnowledgeQueryResult.Unavailable("礼物喜好", $"找不到名为“{name}”的村民，无法可靠回答。");

        List<string> loved = new();
        List<string> liked = new();
        foreach (string itemId in Game1.objectData.Keys.Take(MaximumGiftCandidates))
        {
            try
            {
                Item item = ItemRegistry.Create($"(O){itemId}");
                if (!item.canBeGivenAsGift())
                    continue;

                int taste = npc.getGiftTasteForThisItem(item);
                List<string>? target = taste switch
                {
                    0 => loved,
                    2 => liked,
                    _ => null
                };
                if (target is null || target.Contains(item.DisplayName, StringComparer.CurrentCulture))
                    continue;

                target.Add(item.DisplayName);
            }
            catch
            {
                // Modded or contextual items can reject generic construction; omit them.
            }
        }

        string displayName = string.IsNullOrWhiteSpace(npc.displayName) ? npc.Name : npc.displayName;
        List<string> lines = new();
        if (loved.Count > 0)
            lines.Add($"最爱：{string.Join("、", loved.OrderBy(value => value).Take(MaximumGiftResultsPerGroup))}");
        if (liked.Count > 0)
            lines.Add($"喜欢：{string.Join("、", liked.OrderBy(value => value).Take(MaximumGiftResultsPerGroup))}");
        if (lines.Count == 0)
            return KnowledgeQueryResult.Unavailable("礼物喜好", $"本地数据中没有可可靠列出的 {displayName} 礼物喜好。");

        lines.Add("以上是从当前游戏数据逐项验证的部分示例。");
        return new KnowledgeQueryResult(true, $"{displayName} 的礼物喜好", lines);
    }

    private KnowledgeQueryResult QueryCommunityCenter()
    {
        if (Game1.MasterPlayer.hasCompletedCommunityCenter())
        {
            return new KnowledgeQueryResult(
                true,
                "社区中心",
                new[] { "社区中心已经完成。" });
        }

        CommunityCenter? center = Game1.locations.OfType<CommunityCenter>().FirstOrDefault();
        if (center is null)
            return KnowledgeQueryResult.Unavailable("社区中心", "当前存档中找不到社区中心状态。");

        List<string> lines = new();
        foreach ((string key, string? rawValue) in Game1.netWorldState.Value.BundleData)
        {
            if (rawValue is null || lines.Count >= MaximumBundleLines)
                continue;

            string[] keyParts = key.Split('/');
            if (keyParts.Length < 2 || !int.TryParse(keyParts[1], out int bundleId))
                continue;

            bool isComplete;
            try
            {
                isComplete = center.isBundleComplete(bundleId);
            }
            catch
            {
                continue;
            }

            if (isComplete)
                continue;

            string[] fields = rawValue.Split('/');
            if (fields.Length < 3)
                continue;

            string bundleName = fields.Length > 5 && !string.IsNullOrWhiteSpace(fields[5])
                ? fields[5]
                : fields[0];
            string[] ingredientFields = fields[2].Split(' ', StringSplitOptions.RemoveEmptyEntries);
            int ingredientCount = ingredientFields.Length / 3;
            int requiredCount = fields.Length > 4 && int.TryParse(fields[4], out int parsedRequired)
                ? Math.Clamp(parsedRequired, 1, Math.Max(1, ingredientCount))
                : ingredientCount;
            center.bundles.TryGetValue(bundleId, out bool[]? completedSlots);
            int completedCount = completedSlots?.Count(done => done) ?? 0;
            int remainingCount = Math.Max(1, requiredCount - completedCount);

            List<string> candidates = new();
            for (int index = 0; index < ingredientCount; index++)
            {
                if (completedSlots is not null && index < completedSlots.Length && completedSlots[index])
                    continue;

                int fieldIndex = index * 3;
                string itemId = ingredientFields[fieldIndex];
                string stack = ingredientFields[fieldIndex + 1];
                string itemName = this.GetItemName(itemId);
                candidates.Add(stack == "1" ? itemName : $"{itemName}×{stack}");
            }

            if (candidates.Count > 0)
            {
                lines.Add($"{bundleName}：还需 {remainingCount} 格；候选 {string.Join("、", candidates.Take(5))}");
            }
        }

        if (lines.Count == 0)
            return KnowledgeQueryResult.Unavailable("社区中心", "未找到可安全解析的未完成收集包数据。");

        if (lines.Count == MaximumBundleLines)
            lines.Add("未完成内容较多，当前面板只显示前 12 项。");
        return new KnowledgeQueryResult(true, "社区中心还缺什么", lines);
    }

    private string GetItemName(string itemId)
    {
        if (CategoryNames.TryGetValue(itemId, out string? categoryName))
            return categoryName;

        try
        {
            return ItemRegistry.Create($"(O){itemId}").DisplayName;
        }
        catch
        {
            return $"物品 {itemId}";
        }
    }

    private static bool ContextReady()
    {
        return StardewModdingAPI.Context.IsWorldReady && Game1.player is not null;
    }
}
