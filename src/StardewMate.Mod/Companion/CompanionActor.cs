using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewValley;
using StardewMate.Mod.Appearance;
using StardewMate.Mod.Persistence;

namespace StardewMate.Mod.Companion;

internal sealed class CompanionActor
{
    public CompanionActor(NPC visual, ShadowFarmer shadow)
    {
        this.Visual = visual;
        this.Shadow = shadow;
        this.SyncShadow();
    }

    public NPC Visual { get; }

    public ShadowFarmer Shadow { get; }

    public void SyncShadow()
    {
        this.Shadow.Position = this.Visual.Position;
        this.Shadow.currentLocation = this.Visual.currentLocation ?? Game1.player.currentLocation;
        this.Shadow.FacingDirection = this.Visual.FacingDirection;
        this.Shadow.FarmerSprite.faceDirection(this.Visual.FacingDirection);
    }

    public void ApplyAppearance(CompanionAppearanceData appearance)
    {
        CompanionAppearanceService.Apply(this.Shadow, appearance);
    }

    public void WarpTo(GameLocation target, Point tile)
    {
        this.Visual.currentLocation?.characters.Remove(this.Visual);
        this.Visual.controller = null;
        this.Visual.Position = tile.ToVector2() * Game1.tileSize;
        this.Visual.currentLocation = target;
        target.addCharacter(this.Visual);
        this.SyncShadow();
    }

    public void Remove(IMonitor monitor)
    {
        try
        {
            this.Visual.currentLocation?.characters.Remove(this.Visual);
            this.Visual.controller = null;
        }
        catch (Exception ex)
        {
            monitor.Log($"Could not remove companion cleanly: {ex.Message}", LogLevel.Warn);
        }
    }
}
