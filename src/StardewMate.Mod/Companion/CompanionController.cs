using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Locations;
using StardewValley.Pathfinding;
using StardewValley.Tools;
using StardewMate.Core.Navigation;
using StardewMate.Core.Tasks;
using StardewMate.Mod.Appearance;
using StardewMate.Mod.Persistence;

namespace StardewMate.Mod.Companion;

/// <summary>Host-authoritative runtime for the visible companion.</summary>
internal sealed class CompanionController
{
    public const string InternalName = "StardewMateCompanion";

    private const int FollowDistanceTiles = 3;
    private const int TeleportDistanceTiles = 12;
    private const int MaximumStalledTicks = 120;
    private const int FishSearchRadius = 12;
    private const int TrashSearchRadius = 12;

    private readonly IModHelper helper;
    private readonly IMonitor monitor;
    private readonly CompanionTaskCoordinator tasks;
    private readonly int autonomyDelayTicks;

    private CompanionActor? actor;
    private ShadowFarmer? remotePresentation;
    private CompanionAppearanceData appearance = new();
    private int pathCooldown;
    private int idleTicks;
    private int stalledTicks;
    private int behaviorScanCooldown;
    private Vector2 lastPosition;
    private Point? fishStandingTile;
    private Point? fishWaterTile;
    private Point? trashTargetTile;
    private string status = "等待生成";
    private string? failureReason;
    private bool drawFailureLogged;

    public CompanionController(
        IModHelper helper,
        IMonitor monitor,
        CompanionTaskCoordinator tasks,
        int autonomyDelaySeconds)
    {
        this.helper = helper;
        this.monitor = monitor;
        this.tasks = tasks;
        this.autonomyDelayTicks = Math.Clamp(autonomyDelaySeconds, 5, 120) * 60;
    }

    public bool HasFishingRod => Context.IsWorldReady
        && Game1.player.Items.Any(item => item is FishingRod);

    public CompanionActor? Actor => this.actor;

    public void SetAppearance(CompanionAppearanceData value)
    {
        this.appearance = value.Copy();
        if (this.actor is not null)
            this.actor.ApplyAppearance(this.appearance);
        if (this.remotePresentation is not null)
            CompanionAppearanceService.Apply(this.remotePresentation, this.appearance);
    }

    public void EnsureSpawned()
    {
        if (!Context.IsWorldReady || !Context.IsMainPlayer || this.actor is not null)
            return;

        this.RemoveDuplicateCompanions();

        Farm location = Game1.getFarm();
        Point farmhouseEntry = location.GetMainFarmHouseEntry();
        Point spawnTile = this.FindSafeNearbyTile(
            location,
            new Point(farmhouseEntry.X, farmhouseEntry.Y + 1));
        AnimatedSprite sprite = new(
            CompanionSpriteFactory.AssetName.Replace('/', '\\'),
            0,
            16,
            32);
        NPC visual = new(
            sprite,
            spawnTile.ToVector2() * Game1.tileSize,
            location.NameOrUniqueName,
            facingDir: 2,
            name: InternalName,
            portrait: null,
            eventActor: false)
        {
            displayName = "StardewMate",
            farmerPassesThrough = true,
            HideShadow = true
        };
        location.addCharacter(visual);

        ShadowFarmer shadow = new()
        {
            UniqueMultiplayerID = this.helper.Multiplayer.GetNewID(),
            Name = InternalName + "_shadow",
            displayName = "StardewMate",
            Speed = 2,
            MaxItems = 36
        };
        this.actor = new CompanionActor(visual, shadow);
        this.actor.ApplyAppearance(this.appearance);
        this.lastPosition = visual.Position;
        this.status = "已出现，正在跟随房主";
        this.failureReason = null;
        this.monitor.Log("Spawned StardewMate companion with a non-networked shadow farmer.", LogLevel.Info);
    }

    public void Update(int currentDay)
    {
        if (!Context.IsWorldReady || !Context.IsMainPlayer)
            return;

        this.EnsureSpawned();
        if (this.actor is null)
            return;

        this.actor.Visual.farmerPassesThrough = true;
        this.actor.Visual.HideShadow = true;
        this.actor.SyncShadow();
        this.TickProgressWatchdog();

        if (this.pathCooldown > 0)
            this.pathCooldown--;
        if (this.behaviorScanCooldown > 0)
            this.behaviorScanCooldown--;

        if (this.tasks.CurrentTask is { Source: CompanionTaskSource.Autonomous }
            && IdleBehaviorSelector.Select(this.HasFishingRod) != this.tasks.Mode)
        {
            this.tasks.ApplyAutonomous(this.HasFishingRod, currentDay);
            this.ResetBehaviorTargets();
        }

        if (this.tasks.CurrentTask is null && this.tasks.Mode == CompanionMode.Follow)
        {
            this.idleTicks++;
            if (this.idleTicks >= this.autonomyDelayTicks)
            {
                this.tasks.ApplyAutonomous(this.HasFishingRod, currentDay);
                this.idleTicks = 0;
                this.ResetBehaviorTargets();
            }
        }
        else
        {
            this.idleTicks = 0;
        }

        switch (this.tasks.Mode)
        {
            case CompanionMode.Follow:
                this.UpdateFollow();
                break;
            case CompanionMode.Fish:
                this.UpdateFish();
                break;
            case CompanionMode.TrashForage:
                this.UpdateTrashForage();
                break;
            case CompanionMode.Stopped:
                this.actor.Visual.controller = null;
                this.actor.Visual.Halt();
                this.status = "已停止，等待玩家指令";
                break;
            case CompanionMode.Disabled:
            default:
                break;
        }
    }

    public void OnTaskChanged()
    {
        this.ResetBehaviorTargets();
        this.failureReason = null;
        this.idleTicks = 0;
        if (this.actor is not null)
        {
            this.actor.Visual.controller = null;
            this.actor.Visual.Halt();
        }
    }

    public CompanionRuntimeSnapshot GetSnapshot(bool enabled)
    {
        NPC? npc = this.actor?.Visual;
        return new CompanionRuntimeSnapshot
        {
            Enabled = enabled,
            Mode = enabled ? this.tasks.Mode : CompanionMode.Disabled,
            Status = enabled ? this.status : "未启用",
            CurrentTask = this.tasks.CurrentTask?.Description ?? "无",
            FailureReason = this.failureReason,
            LocationName = npc?.currentLocation?.NameOrUniqueName ?? string.Empty,
            TileX = npc?.Tile.X ?? 0,
            TileY = npc?.Tile.Y ?? 0
        };
    }

    public void Draw(SpriteBatch spriteBatch, bool enabled)
    {
        if (!enabled || !Context.IsWorldReady)
            return;

        NPC? visual = this.actor?.Visual
            ?? Game1.currentLocation.characters
                .FirstOrDefault(character => character.Name == InternalName);
        if (visual is null || !ReferenceEquals(visual.currentLocation, Game1.currentLocation))
            return;

        ShadowFarmer? presentation = this.actor?.Shadow;
        presentation ??= this.remotePresentation ??= this.CreateRemotePresentation();
        presentation.Position = visual.Position;
        presentation.currentLocation = visual.currentLocation;
        presentation.FacingDirection = visual.FacingDirection;
        presentation.FarmerSprite.faceDirection(visual.FacingDirection);

        try
        {
            presentation.draw(spriteBatch);
        }
        catch (Exception ex)
        {
            if (!this.drawFailureLogged)
            {
                this.drawFailureLogged = true;
                this.monitor.Log($"Could not draw Farmer-style companion: {ex.Message}", LogLevel.Warn);
            }
        }
    }

    public void Cleanup()
    {
        this.actor?.Remove(this.monitor);
        this.actor = null;
        this.remotePresentation = null;
        this.ResetBehaviorTargets();
        this.status = "等待生成";
        this.failureReason = null;
    }

    private void UpdateFollow()
    {
        if (this.actor is null)
            return;

        if (!this.WarpToPlayerLocationIfNeeded())
            return;
        NPC npc = this.actor.Visual;
        Point followAnchor = this.GetSafePlayerAnchor(npc.currentLocation);
        float distance = Vector2.Distance(npc.Tile, followAnchor.ToVector2());

        if (distance > TeleportDistanceTiles)
        {
            this.TeleportNearPlayer("距离过远，已安全回到玩家身边");
            return;
        }

        if (distance <= FollowDistanceTiles)
        {
            npc.controller = null;
            npc.Halt();
            npc.faceGeneralDirection(
                followAnchor.ToVector2() * Game1.tileSize,
                0,
                opposite: false,
                useTileCalculations: false);
            this.status = "跟随中：已在玩家身边";
            return;
        }

        if (this.pathCooldown <= 0)
        {
            Point target = this.FindSafeNearbyTile(npc.currentLocation, followAnchor);
            this.TryStartPath(target, "跟随玩家");
            this.pathCooldown = 15;
        }
    }

    private void UpdateFish()
    {
        if (this.actor is null)
            return;

        if (!this.HasFishingRod)
        {
            this.actor.Visual.controller = null;
            this.actor.Visual.Halt();
            this.status = "Fish：等待鱼竿";
            this.failureReason = "FishingRodMissing";
            return;
        }

        if (!this.WarpToPlayerLocationIfNeeded())
            return;
        NPC npc = this.actor.Visual;

        if (this.fishStandingTile is null || this.fishWaterTile is null)
        {
            if (this.behaviorScanCooldown > 0)
                return;

            this.behaviorScanCooldown = 120;
            if (!this.TryFindFishingSpot(npc.currentLocation, npc.TilePoint, out Point standing, out Point water))
            {
                this.status = "Fish：附近没有安全钓鱼点";
                this.failureReason = "NoSafeFishingSpot";
                return;
            }

            this.fishStandingTile = standing;
            this.fishWaterTile = water;
            this.failureReason = null;
        }

        if (npc.TilePoint == this.fishStandingTile.Value)
        {
            npc.controller = null;
            npc.Halt();
            npc.faceGeneralDirection(
                this.fishWaterTile.Value.ToVector2() * Game1.tileSize,
                0,
                opposite: false,
                useTileCalculations: false);
            this.status = "Fish：在安全水边等待咬钩";
            return;
        }

        if (this.pathCooldown <= 0)
        {
            this.TryStartPath(this.fishStandingTile.Value, "前往安全钓鱼点");
            this.pathCooldown = 30;
        }
    }

    private void UpdateTrashForage()
    {
        if (this.actor is null)
            return;

        if (!this.WarpToPlayerLocationIfNeeded())
            return;
        NPC npc = this.actor.Visual;

        if (this.trashTargetTile is null && this.behaviorScanCooldown <= 0)
        {
            this.behaviorScanCooldown = 300;
            this.trashTargetTile = this.FindNearbyTrashAction(npc.currentLocation, npc.TilePoint);
        }

        if (this.trashTargetTile is null)
        {
            this.status = "TrashForage：低频扫描中，未发现安全目标";
            this.failureReason = null;
            Point safeAnchor = this.GetSafePlayerAnchor(npc.currentLocation);
            if (Vector2.Distance(npc.Tile, safeAnchor.ToVector2()) > 6 && this.pathCooldown <= 0)
            {
                this.TryStartPath(this.FindSafeNearbyTile(npc.currentLocation, safeAnchor), "保持在玩家附近");
                this.pathCooldown = 30;
            }
            return;
        }

        this.status = "TrashForage：发现垃圾桶，仅观察不交互";
        this.failureReason = null;
        this.trashTargetTile = null;
    }

    private void TickProgressWatchdog()
    {
        if (this.actor is null || this.actor.Visual.controller is null)
        {
            this.stalledTicks = 0;
            this.lastPosition = this.actor?.Visual.Position ?? Vector2.Zero;
            return;
        }

        Vector2 current = this.actor.Visual.Position;
        if (Vector2.DistanceSquared(current, this.lastPosition) < 1f)
            this.stalledTicks++;
        else
            this.stalledTicks = 0;

        this.lastPosition = current;
        if (this.stalledTicks < MaximumStalledTicks)
            return;

        this.stalledTicks = 0;
        this.actor.Visual.controller = null;
        this.ResetBehaviorTargets();
        this.TeleportNearPlayer("路径长时间无进展，已取消并恢复到玩家附近");
        this.failureReason = "PathStalledRecovered";
    }

    private void TryStartPath(Point target, string description)
    {
        if (this.actor is null)
            return;

        try
        {
            this.actor.Visual.controller = new PathFindController(
                this.actor.Visual,
                this.actor.Visual.currentLocation,
                target,
                finalFacingDirection: 2);
            this.status = description;
            this.failureReason = null;
        }
        catch (Exception ex)
        {
            this.actor.Visual.controller = null;
            this.failureReason = "PathStartFailed";
            this.status = "无法开始安全路径";
            this.monitor.Log($"Companion path start failed: {ex.Message}", LogLevel.Debug);
        }
    }

    private bool WarpToPlayerLocationIfNeeded()
    {
        if (this.actor is null)
            return false;

        GameLocation playerLocation = Game1.player.currentLocation;
        if (ReferenceEquals(this.actor.Visual.currentLocation, playerLocation))
            return true;

        if (playerLocation is FarmHouse farmhouse && this.IsPlayerInProtectedBedArea(farmhouse))
        {
            this.actor.Visual.controller = null;
            this.actor.Visual.Halt();
            this.status = "在农舍门外等待，避免堵住床边通道";
            return false;
        }

        Point tile = this.FindSafeNearbyTile(playerLocation, this.GetSafePlayerAnchor(playerLocation));
        this.actor.WarpTo(playerLocation, tile);
        this.ResetBehaviorTargets();
        this.status = "已跟随玩家切换地点";
        return true;
    }

    private void TeleportNearPlayer(string reason)
    {
        if (this.actor is null)
            return;

        GameLocation location = Game1.player.currentLocation;
        Point tile = this.FindSafeNearbyTile(location, this.GetSafePlayerAnchor(location));
        this.actor.WarpTo(location, tile);
        this.status = reason;
        this.monitor.Log(reason, LogLevel.Debug);
    }

    private Point FindSafeNearbyTile(GameLocation location, Point anchor)
    {
        Point[] offsets =
        {
            new(-1, 0),
            new(1, 0),
            new(0, 1),
            new(0, -1),
            new(-1, 1),
            new(1, 1),
            Point.Zero
        };

        foreach (Point offset in offsets)
        {
            Point candidate = new(anchor.X + offset.X, anchor.Y + offset.Y);
            if (candidate != Game1.player.TilePoint && this.IsSafeStandTile(location, candidate))
                return candidate;
        }

        return anchor;
    }

    private bool TryFindFishingSpot(
        GameLocation location,
        Point origin,
        out Point standingTile,
        out Point waterTile)
    {
        standingTile = Point.Zero;
        waterTile = Point.Zero;
        float bestDistance = float.MaxValue;
        Point[] directions = { new(0, -1), new(1, 0), new(0, 1), new(-1, 0) };

        for (int x = origin.X - FishSearchRadius; x <= origin.X + FishSearchRadius; x++)
        {
            for (int y = origin.Y - FishSearchRadius; y <= origin.Y + FishSearchRadius; y++)
            {
                if (!this.IsInBounds(location, x, y) || !location.isWaterTile(x, y))
                    continue;

                foreach (Point direction in directions)
                {
                    Point candidate = new(x + direction.X, y + direction.Y);
                    if (!this.IsSafeStandTile(location, candidate)
                        || candidate == Game1.player.TilePoint)
                    {
                        continue;
                    }

                    float distance = Vector2.DistanceSquared(origin.ToVector2(), candidate.ToVector2());
                    if (distance >= bestDistance)
                        continue;

                    bestDistance = distance;
                    standingTile = candidate;
                    waterTile = new Point(x, y);
                }
            }
        }

        return bestDistance < float.MaxValue;
    }

    private Point? FindNearbyTrashAction(GameLocation location, Point origin)
    {
        for (int radius = 1; radius <= TrashSearchRadius; radius++)
        {
            for (int x = origin.X - radius; x <= origin.X + radius; x++)
            {
                for (int y = origin.Y - radius; y <= origin.Y + radius; y++)
                {
                    if (Math.Abs(x - origin.X) != radius && Math.Abs(y - origin.Y) != radius)
                        continue;
                    if (!this.IsInBounds(location, x, y))
                        continue;

                    string? action = location.doesTileHaveProperty(x, y, "Action", "Buildings");
                    if (action is not null
                        && (action.StartsWith("Garbage", StringComparison.OrdinalIgnoreCase)
                            || action.StartsWith("Trash", StringComparison.OrdinalIgnoreCase)))
                    {
                        return new Point(x, y);
                    }
                }
            }
        }

        return null;
    }

    private bool IsSafeStandTile(GameLocation location, Point tile)
    {
        if (!this.IsInBounds(location, tile.X, tile.Y)
            || location.isWaterTile(tile.X, tile.Y))
        {
            return false;
        }

        try
        {
            return location.isTilePassable(tile.ToVector2());
        }
        catch
        {
            return false;
        }
    }

    private bool IsInBounds(GameLocation location, int x, int y)
    {
        return x >= 0
            && y >= 0
            && x < location.Map.Layers[0].LayerWidth
            && y < location.Map.Layers[0].LayerHeight;
    }

    private void ResetBehaviorTargets()
    {
        this.fishStandingTile = null;
        this.fishWaterTile = null;
        this.trashTargetTile = null;
        this.behaviorScanCooldown = 0;
    }

    private void RemoveDuplicateCompanions()
    {
        foreach (GameLocation location in Game1.locations)
        {
            foreach (NPC duplicate in location.characters
                .Where(character => character.Name == InternalName)
                .OfType<NPC>()
                .ToArray())
            {
                location.characters.Remove(duplicate);
            }
        }
    }

    private Point GetSafePlayerAnchor(GameLocation location)
    {
        if (location is FarmHouse farmhouse)
        {
            try
            {
                Point bed = farmhouse.GetPlayerBedSpot();
                Point player = Game1.player.TilePoint;
                if (CompanionSpawnPolicy.ShouldUseFarmhouseEntry(
                        player.X,
                        player.Y,
                        bed.X,
                        bed.Y))
                {
                    return farmhouse.getEntryLocation();
                }
            }
            catch
            {
                return farmhouse.getEntryLocation();
            }
        }

        return Game1.player.TilePoint;
    }

    private bool IsPlayerInProtectedBedArea(FarmHouse farmhouse)
    {
        try
        {
            Point bed = farmhouse.GetPlayerBedSpot();
            Point player = Game1.player.TilePoint;
            return CompanionSpawnPolicy.ShouldUseFarmhouseEntry(
                player.X,
                player.Y,
                bed.X,
                bed.Y);
        }
        catch
        {
            return true;
        }
    }

    private ShadowFarmer CreateRemotePresentation()
    {
        ShadowFarmer presentation = new()
        {
            Name = InternalName + "_presentation",
            displayName = "StardewMate"
        };
        CompanionAppearanceService.Apply(presentation, this.appearance);
        return presentation;
    }
}
