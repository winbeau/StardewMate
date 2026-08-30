namespace StardewMate.Core.Memory;

public sealed class CompanionMemoryState
{
    public const int ShortTermCapacity = 24;
    public const int MidTermCapacity = 16;
    public const int LongTermCapacity = 32;

    public List<MemoryEntry> ShortTerm { get; set; } = new();

    public List<MemoryEntry> MidTerm { get; set; } = new();

    public List<MemoryEntry> LongTerm { get; set; } = new();

    public void Add(MemoryEntry entry)
    {
        List<MemoryEntry> target = entry.Layer switch
        {
            MemoryLayer.ShortTerm => this.ShortTerm,
            MemoryLayer.MidTerm => this.MidTerm,
            MemoryLayer.LongTerm => this.LongTerm,
            _ => throw new ArgumentOutOfRangeException(nameof(entry))
        };
        int capacity = entry.Layer switch
        {
            MemoryLayer.ShortTerm => ShortTermCapacity,
            MemoryLayer.MidTerm => MidTermCapacity,
            MemoryLayer.LongTerm => LongTermCapacity,
            _ => 0
        };

        target.Add(entry);
        if (target.Count > capacity)
            target.RemoveRange(0, target.Count - capacity);
    }
}
