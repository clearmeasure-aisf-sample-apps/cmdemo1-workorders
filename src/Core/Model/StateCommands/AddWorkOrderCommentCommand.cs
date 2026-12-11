using ClearMeasure.Bootcamp.Core.FeatureFlags;
using ClearMeasure.Bootcamp.Core.Model.FieldRules;
using MediatR;

namespace ClearMeasure.Bootcamp.Core.Model.StateCommands;

/// <summary>
/// Adds a comment to a work order's discussion thread.
/// </summary>
[RequiresFeature(FeatureFlagNames.WorkOrderComments)]
public record AddWorkOrderCommentCommand(Guid WorkOrderId, Guid AuthorEmployeeId, string Text)
    : IRequest<WorkOrderComment>, IRemotableRequest
{
    public WorkOrderComment CreateComment(DateTime createdDate)
    {
        var text = WorkOrderCommentRule.Normalize(Text);
        var error = WorkOrderCommentRule.Validate(text);
        if (error is not null)
        {
            throw new ArgumentException(error, nameof(Text));
        }

        return new WorkOrderComment
        {
            WorkOrderId = WorkOrderId,
            AuthorEmployeeId = AuthorEmployeeId,
            Text = text,
            CreatedDate = createdDate
        };
    }
}
