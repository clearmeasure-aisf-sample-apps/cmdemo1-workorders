using ClearMeasure.Bootcamp.Core.Model.StateCommands;
using ClearMeasure.Bootcamp.Core.Validation;
using FluentValidation.TestHelper;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.Core.Validation;

/// <summary>
/// The required-field guard of <see cref="DeleteSearchViewCommand"/>: both the owning user name and the
/// saved view id must arrive, because the handler scopes the delete to <c>(Id, EmployeeId)</c> and a missing
/// user resolves to "User not found." instead of deleting nothing.
/// </summary>
[TestFixture]
public class DeleteSearchViewCommandValidatorTests
{
    private static readonly Guid ViewId = Guid.Parse("8e2a1c34-6b7d-4f0a-9c11-2d5e8a3b7c60");

    private readonly DeleteSearchViewCommandValidator _validator = new();

    [Test]
    public void ShouldPass_WhenUserNameAndIdAreSet()
    {
        _validator.TestValidate(new DeleteSearchViewCommand("hsimpson", ViewId)).IsValid.ShouldBeTrue();
    }

    [Test]
    public void ShouldPass_WhenUserNameIsADomainAccountContainingBackslash()
    {
        _validator.TestValidate(new DeleteSearchViewCommand(@"CLEARMEASURE\hsimpson", ViewId))
            .ShouldNotHaveValidationErrorFor(x => x.UserName);
    }

    [TestCase("")]
    [TestCase("   ")]
    [TestCase(null)]
    public void ShouldFail_WhenUserNameIsMissing(string? userName)
    {
        _validator.TestValidate(new DeleteSearchViewCommand(userName!, ViewId))
            .ShouldHaveValidationErrorFor(x => x.UserName);
    }

    [Test]
    public void ShouldFail_WhenIdIsTheEmptyGuid()
    {
        _validator.TestValidate(new DeleteSearchViewCommand("hsimpson", Guid.Empty))
            .ShouldHaveValidationErrorFor(x => x.Id);
    }

    [Test]
    public void ShouldNotFail_WhenIdIsAnyNonEmptyGuid()
    {
        _validator.TestValidate(new DeleteSearchViewCommand("hsimpson", Guid.Parse("00000000-0000-0000-0000-000000000001")))
            .ShouldNotHaveValidationErrorFor(x => x.Id);
    }

    [Test]
    public void ShouldFailOnBothFields_WhenUserNameAndIdAreMissing()
    {
        var result = _validator.TestValidate(new DeleteSearchViewCommand("", Guid.Empty));

        result.IsValid.ShouldBeFalse();
        result.ShouldHaveValidationErrorFor(x => x.UserName);
        result.ShouldHaveValidationErrorFor(x => x.Id);
        result.Errors.Count.ShouldBe(2);
    }
}
