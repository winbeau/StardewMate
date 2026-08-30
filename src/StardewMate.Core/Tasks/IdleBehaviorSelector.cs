namespace StardewMate.Core.Tasks;

public static class IdleBehaviorSelector
{
    public static CompanionMode Select(bool hasFishingRod)
    {
        return hasFishingRod ? CompanionMode.Fish : CompanionMode.TrashForage;
    }
}
