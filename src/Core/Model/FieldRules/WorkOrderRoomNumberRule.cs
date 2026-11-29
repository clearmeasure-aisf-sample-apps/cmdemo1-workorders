namespace ClearMeasure.Bootcamp.Core.Model.FieldRules;

/// <summary>
/// Work-order room number rules.
/// <see cref="Message"/> can be referenced from DataAnnotations attributes.
/// </summary>
public static class WorkOrderRoomNumberRule
{
    /// <summary>Maximum length of a changed <see cref="WorkOrder.RoomNumber"/> entry in the form.</summary>
    public const int EntryMaxLength = WorkOrder.RoomNumberEntryMaxLength;

    /// <summary>Maximum length of a stored <see cref="WorkOrder.RoomNumber"/>.</summary>
    public const int MaxLength = WorkOrder.RoomNumberMaxLength;

    /// <summary>User-visible message when a changed room number entry is too long.</summary>
    public const string Message = "Room number cannot exceed 50 characters.";

    /// <summary>
    /// Room entry length error when the value changed; an unchanged legacy room is allowed.
    /// </summary>
    public static string? ValidateChanged(string? roomNumber, string? previousRoomNumber) =>
        roomNumber != previousRoomNumber && Exceeds(roomNumber, EntryMaxLength)
            ? Message
            : null;

    /// <summary>Cuts a room number to <see cref="MaxLength"/> characters for storage.</summary>
    public static string TruncateForStorage(string roomNumber) =>
        roomNumber.Length <= MaxLength ? roomNumber : roomNumber[..MaxLength];

    /// <summary>True when <paramref name="value"/> is longer than <paramref name="maxLength"/>.</summary>
    private static bool Exceeds(string? value, int maxLength) =>
        value is { Length: var length } && length > maxLength;
}
