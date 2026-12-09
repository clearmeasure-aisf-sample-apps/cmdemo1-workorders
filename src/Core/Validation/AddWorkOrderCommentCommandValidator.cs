using ClearMeasure.Bootcamp.Core.Model.FieldRules;
using ClearMeasure.Bootcamp.Core.Model.StateCommands;
using FluentValidation;

namespace ClearMeasure.Bootcamp.Core.Validation;

public sealed class AddWorkOrderCommentCommandValidator : AbstractValidator<AddWorkOrderCommentCommand>
{
    public AddWorkOrderCommentCommandValidator()
    {
        RuleFor(x => x.WorkOrderId).NotEmpty();
        RuleFor(x => x.AuthorEmployeeId).NotEmpty();
        RuleFor(x => x.Text)
            .Custom((text, context) =>
            {
                var error = WorkOrderCommentRule.Validate(text);
                if (error is not null)
                {
                    context.AddFailure(error);
                }
            });
    }
}
