namespace StardewMate.Core.Memory;

public sealed class MemoryEntry
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");

    public MemoryLayer Layer { get; set; }

    public MemorySpeaker Speaker { get; set; }

    public int Day { get; set; }

    public string Content { get; set; } = string.Empty;

    public double Importance { get; set; }
}
