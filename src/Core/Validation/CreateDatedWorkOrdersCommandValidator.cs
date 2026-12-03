using ClearMeasure.Bootcamp.Core.Model.FieldRules;
using ClearMeasure.Bootcamp.Core.Model.StateCommands;
using FluentValidation;

// ReSharper disable UnusedType.Global -- Qodana C6 (#9039): discovered via FluentValidation's
// assembly-scan/DI reflection, not by direct reference; qodana.yaml exclude is documentation-only.
namespace ClearMeasure.Bootcamp.Core.Validation;

/// <summary>
/// FluentValidation for <see cref="CreateDatedWorkOrdersCommand"/> (#1824). HTTP uses this via
/// <c>HttpEnvelopeValidatorSet</c>. In-process handlers inject this concrete type (not
/// <c>IValidator&lt;T&gt;</c>) for shape rules and map failures to Failed results. The batch-size message
/// is sourced from <see cref="CreateDatedWorkOrdersCommand.BatchCannotExceed"/> so the wording is
/// single-sourced; DueDates empty / batch-size checks remain on
/// <see cref="CreateDatedWorkOrdersCommand.FindRuleViolations"/>.
/// </summary>
public sealed class CreateDatedWorkOrdersCommandValidator : AbstractValidator<CreateDatedWorkOrdersCommand>
{
    public CreateDatedWorkOrdersCommandValidator()
    {
        RuleFor(x => x.CreatorUsername).NotEmpty();
        RuleFor(x => x.AssigneeUsername).NotEmpty();
        RuleFor(x => x.Title).NotEmpty();
        RuleFor(x => x.Description)
            .NotEmpty()
            .MaximumLength(WorkOrderDescriptionRule.MaxLength)
            .WithMessage(WorkOrderDescriptionRule.Message);
        RuleFor(x => x.DueDates)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .Must(dates => dates.Count <= CreateDatedWorkOrdersCommand.MaximumBatchSize)
            .WithMessage(CreateDatedWorkOrdersCommand.BatchCannotExceed);
    }
}
