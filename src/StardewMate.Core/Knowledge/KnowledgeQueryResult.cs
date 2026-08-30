namespace StardewMate.Core.Knowledge;

public sealed record KnowledgeQueryResult(
    bool Succeeded,
    string Title,
    IReadOnlyList<string> Lines,
    string? FailureReason = null)
{
    public static KnowledgeQueryResult Unavailable(string title, string reason)
    {
        return new KnowledgeQueryResult(false, title, Array.Empty<string>(), reason);
    }
}
