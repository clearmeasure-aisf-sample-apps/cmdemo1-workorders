namespace ClearMeasure.Bootcamp.UI.Uno.Presentation;

/// <summary>Employee option displayed in the login dropdown.</summary>
public sealed record LoginEmployeeOption(string UserName, string DropdownLabel, string FullName)
{
    /// <inheritdoc />
    public override string ToString() => DropdownLabel;
}
