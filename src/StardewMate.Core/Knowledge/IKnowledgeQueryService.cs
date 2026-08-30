using StardewMate.Core.Intents;

namespace StardewMate.Core.Knowledge;

public interface IKnowledgeQueryService
{
    KnowledgeQueryResult Query(RoutedIntent intent);
}
