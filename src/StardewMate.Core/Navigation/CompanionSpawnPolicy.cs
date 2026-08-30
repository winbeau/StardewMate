namespace StardewMate.Core.Navigation;

public static class CompanionSpawnPolicy
{
    public const int BedAvoidanceRadius = 5;

    public static bool ShouldUseFarmhouseEntry(
        int playerTileX,
        int playerTileY,
        int bedTileX,
        int bedTileY)
    {
        int distance = Math.Max(
            Math.Abs(playerTileX - bedTileX),
            Math.Abs(playerTileY - bedTileY));
        return distance <= BedAvoidanceRadius;
    }
}
