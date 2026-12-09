using ClearMeasure.Bootcamp.Core.Model.FieldRules;
using ClearMeasure.Bootcamp.Core.Model.StateCommands;
using ClearMeasure.Bootcamp.Core.Validation;
using FluentValidation.TestHelper;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.Core.Validation;

[TestFixture]
public class AddWorkOrderCommentCommandValidatorTests
{
    private readonly AddWorkOrderCommentCommandValidator _validator = new();

    [Test]
    public void ShouldPass_WhenAllFieldsValid()
    {
        _validator.TestValidate(new AddWorkOrderCommentCommand(Guid.NewGuid(), Guid.NewGuid(), "A comment"))
            .IsValid.ShouldBeTrue();
    }

    [Test]
    public void ShouldFail_WhenWorkOrderIdIsEmpty()
    {
        _validator.TestValidate(new AddWorkOrderCommentCommand(Guid.Empty, Guid.NewGuid(), "A comment"))
            .ShouldHaveValidationErrorFor(x => x.WorkOrderId);
    }

    [Test]
    public void ShouldFail_WhenAuthorEmployeeIdIsEmpty()
    {
        _validator.TestValidate(new AddWorkOrderCommentCommand(Guid.NewGuid(), Guid.Empty, "A comment"))
            .ShouldHaveValidationErrorFor(x => x.AuthorEmployeeId);
    }

    [Test]
    public void ShouldFail_WhenTextIsEmpty()
    {
        var result = _validator.TestValidate(
            new AddWorkOrderCommentCommand(Guid.NewGuid(), Guid.NewGuid(), string.Empty));

        result.ShouldHaveValidationErrorFor(x => x.Text);
        result.Errors.Single().ErrorMessage.ShouldBe(WorkOrderCommentRule.RequiredMessage);
    }

    [Test]
    public void ShouldFail_WhenTextIsWhitespaceOnly()
    {
        var result = _validator.TestValidate(
            new AddWorkOrderCommentCommand(Guid.NewGuid(), Guid.NewGuid(), "   "));

        result.ShouldHaveValidationErrorFor(x => x.Text);
        result.Errors.Single().ErrorMessage.ShouldBe(WorkOrderCommentRule.RequiredMessage);
    }

    [Test]
    public void ShouldFail_WhenTextIsLongerThanMaxLength()
    {
        var result = _validator.TestValidate(
            new AddWorkOrderCommentCommand(Guid.NewGuid(), Guid.NewGuid(), new string('x', WorkOrderCommentRule.MaxLength + 1)));

        result.ShouldHaveValidationErrorFor(x => x.Text);
        result.Errors.Single().ErrorMessage.ShouldBe(WorkOrderCommentRule.Message);
    }

    [Test]
    public void ShouldPass_WhenTextIsExactlyMaxLength()
    {
        _validator.TestValidate(
            new AddWorkOrderCommentCommand(Guid.NewGuid(), Guid.NewGuid(), new string('x', WorkOrderCommentRule.MaxLength)))
            .IsValid.ShouldBeTrue();
    }
}
