using Microsoft.Xna.Framework.Graphics;
using StardewValley;

namespace StardewMate.Mod.Companion;

/// <summary>
/// Mechanics-only farmer paired with the visible NPC. It is never inserted into
/// <see cref="Game1.otherFarmers"/> or persisted as a real player.
/// </summary>
internal sealed class ShadowFarmer : Farmer
{
    public override void draw(SpriteBatch b)
    {
    }
}
