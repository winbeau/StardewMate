using StardewMate.Core.Tasks;
using StardewMate.Mod.Companion;

namespace StardewMate.Mod.Multiplayer;

internal static class CompanionMultiplayerProtocol
{
    public const string StateMessageType = "Companion/State";
    private const int MaximumTextLength = 240;

    public static CompanionStateMessage Create(
        ulong saveId,
        long stateVersion,
        CompanionRuntimeSnapshot snapshot)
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
            TileY = snapshot.TileY
        };
    }

    public static bool TryValidate(
        CompanionStateMessage? message,
        ulong expectedSaveId,
        long minimumStateVersion,
        out CompanionRuntimeSnapshot snapshot)
    {
        snapshot = new CompanionRuntimeSnapshot();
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
            || !float.IsFinite(message.TileY))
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
        return true;
    }

    public static string Signature(CompanionRuntimeSnapshot snapshot)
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
            MathF.Round(snapshot.TileY, 1));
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
}
