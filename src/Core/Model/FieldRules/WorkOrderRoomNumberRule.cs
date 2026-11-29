namespace ClearMeasure.Bootcamp.Core.Model.FieldRules;

/// <summary>
/// Value object for work-order room number entry length rules.
/// <see cref="MaxLength"/> and the message constant can be referenced from DataAnnotations attributes.
/// </summary>
public readonly record struct WorkOrderRoomNumberRule
{
    /// <summary>Maximum length of a changed <see cref="WorkOrder.RoomNumber"/> entry in the form.</summary>
    public const int MaxLength = WorkOrder.RoomNumberEntryMaxLength;

    /// <summary>User-visible message when a changed room number entry is too long.</summary>
    public const string Message = "Room number cannot exceed 50 characters.";

    /// <summary>Room entry length error, or null when within <see cref="MaxLength"/>.</summary>
    public static string? Validate(string? roomNumber) =>
        Exceeds(roomNumber, MaxLength) ? Message : null;

    /// <summary>
    /// Room entry length error when the value changed; an unchanged legacy room is allowed.
    /// </summary>
    public static string? ValidateChanged(string? roomNumber, string? previousRoomNumber) =>
        roomNumber != previousRoomNumber && Exceeds(roomNumber, MaxLength)
            ? Message
            : null;

    /// <summary>True when <paramref name="value"/> is longer than <paramref name="maxLength"/>.</summary>
    private static bool Exceeds(string? value, int maxLength) =>
        value is { Length: var length } && length > maxLength;
}
