namespace StardewMate.Core.Agents;

/// <summary>Future out-of-process agent boundary. No implementation is enabled in v0.1.</summary>
public interface ICompanionAgentClient
{
    Task<CompanionAgentReply> AskAsync(
        CompanionAgentRequest request,
        CancellationToken cancellationToken);
}

public sealed record CompanionAgentRequest(string Message, IReadOnlyList<string> Context);

public sealed record CompanionAgentReply(bool Succeeded, string Text, string? FailureReason = null);
