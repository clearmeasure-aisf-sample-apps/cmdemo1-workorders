// ReSharper disable PropertyCanBeMadeInitOnly.Global -- Qodana P5 (#9440): NHibernate proxy / System.Text.Json set-by-convention requires mutable setters

namespace ClearMeasure.Bootcamp.Core.Model;

/// <summary>
/// A single comment in the discussion thread of a work order.
/// </summary>
public class WorkOrderComment
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid WorkOrderId { get; set; }
    public Guid AuthorEmployeeId { get; set; }

    /// <summary>Comment body; never empty and never longer than <see cref="FieldRules.WorkOrderCommentRule.MaxLength"/> characters.</summary>
    public string Text { get; set; } = string.Empty;

    public DateTime CreatedDate { get; set; }

    public Employee? Author { get; set; }
}
