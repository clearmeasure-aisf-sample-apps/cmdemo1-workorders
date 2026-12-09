using ClearMeasure.Bootcamp.Core.Queries;
using FluentValidation;

namespace ClearMeasure.Bootcamp.Core.Validation;

public sealed class WorkOrderCommentsQueryValidator : AbstractValidator<WorkOrderCommentsQuery>
{
    public WorkOrderCommentsQueryValidator()
    {
        RuleFor(x => x.WorkOrderId).NotEmpty();
    }
}
