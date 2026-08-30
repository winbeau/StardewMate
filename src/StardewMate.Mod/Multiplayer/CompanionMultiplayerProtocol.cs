using StardewMate.Core.Tasks;
using StardewMate.Mod.Appearance;
using StardewMate.Mod.Companion;
using StardewMate.Mod.Persistence;

namespace StardewMate.Mod.Multiplayer;

internal static class CompanionMultiplayerProtocol
{
    public const string StateMessageType = "Companion/State";
    private const int MaximumTextLength = 240;

    public static CompanionStateMessage Create(
        ulong saveId,
        long stateVersion,
        CompanionRuntimeSnapshot snapshot,
        CompanionAppearanceData appearance)
    {
        return new CompanionStateMessage
        {
            SaveId = saveId,
            StateVersion = stateVersion,
            Enabled = snapshot.Enabled,
            Mode = snapshot.Mode,
            Status = Clamp(snapshot.Status),
            CurrentTask = Clamp(snapshot.CurrentTask),
            FailureReason = ClampNullable(snapshot.FailureReason),
            LocationName = Clamp(snapshot.LocationName),
            TileX = snapshot.TileX,
            TileY = snapshot.TileY,
            Appearance = appearance.Copy()
        };
    }

    public static bool TryValidate(
        CompanionStateMessage? message,
        ulong expectedSaveId,
        long minimumStateVersion,
        out CompanionRuntimeSnapshot snapshot,
        out CompanionAppearanceData appearance)
    {
        snapshot = new CompanionRuntimeSnapshot();
        appearance = new CompanionAppearanceData();
        if (message is null
            || message.ProtocolVersion != CompanionStateMessage.CurrentProtocolVersion
            || message.SaveId != expectedSaveId
            || message.StateVersion <= 0
            || message.StateVersion <= minimumStateVersion
            || !Enum.IsDefined(typeof(CompanionMode), message.Mode)
            || !IsValidText(message.Status)
            || !IsValidText(message.CurrentTask)
            || !IsValidNullableText(message.FailureReason)
            || !IsValidText(message.LocationName)
            || !float.IsFinite(message.TileX)
            || !float.IsFinite(message.TileY)
            || !IsValidAppearance(message.Appearance))
        {
            return false;
        }

        snapshot = new CompanionRuntimeSnapshot
        {
            Enabled = message.Enabled,
            Mode = message.Enabled ? message.Mode : CompanionMode.Disabled,
            Status = message.Status,
            CurrentTask = message.CurrentTask,
            FailureReason = message.FailureReason,
            LocationName = message.LocationName,
            TileX = message.TileX,
            TileY = message.TileY
        };
        appearance = message.Appearance.Copy();
        return true;
    }

    public static string Signature(
        CompanionRuntimeSnapshot snapshot,
        CompanionAppearanceData appearance)
    {
        return string.Join(
            "|",
            snapshot.Enabled,
            snapshot.Mode,
            snapshot.Status,
            snapshot.CurrentTask,
            snapshot.FailureReason,
            snapshot.LocationName,
            MathF.Round(snapshot.TileX, 1),
            MathF.Round(snapshot.TileY, 1),
            CompanionAppearanceService.Signature(appearance));
    }

    private static string Clamp(string? value)
    {
        string text = value ?? string.Empty;
        return text.Length <= MaximumTextLength ? text : text[..MaximumTextLength];
    }

    private static string? ClampNullable(string? value)
    {
        return value is null ? null : Clamp(value);
    }

    private static bool IsValidText(string? value)
    {
        return value is not null && value.Length <= MaximumTextLength;
    }

    private static bool IsValidNullableText(string? value)
    {
        return value is null || value.Length <= MaximumTextLength;
    }

    private static bool IsValidAppearance(CompanionAppearanceData? appearance)
    {
        return appearance is not null
            && appearance.Skin is >= 0 and <= 23
            && appearance.Hair is >= 0 and <= 10000
            && appearance.Accessory is >= -1 and <= 29
            && IsValidStyleId(appearance.Shirt)
            && IsValidStyleId(appearance.Pants)
            && IsValidStyleId(appearance.Shoes);
    }

    private static bool IsValidStyleId(string? value)
    {
        return !string.IsNullOrWhiteSpace(value) && value.Length <= 64;
    }
}
