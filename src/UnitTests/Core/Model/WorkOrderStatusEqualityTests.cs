using System.Linq;
using System.Reflection;
using ClearMeasure.Bootcamp.Core.Model;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.Core.Model;

[TestFixture]
public class WorkOrderStatusEqualityTests
{
    [Test]
    public void ShouldConsiderStatusesFromDifferentFactoryMethodsEqualByValue()
    {
        var fromCode = WorkOrderStatus.FromCode("DRT");
        var fromKey = WorkOrderStatus.FromKey("draft");

        (fromCode == fromKey).ShouldBeTrue();
        (fromCode != fromKey).ShouldBeFalse();
        (WorkOrderStatus.Draft == WorkOrderStatus.FromKey("draft")).ShouldBeTrue();
    }

    [Test]
    public void ShouldConsiderDifferentStatusesUnequalByValue()
    {
        (WorkOrderStatus.Draft == WorkOrderStatus.Assigned).ShouldBeFalse();
        (WorkOrderStatus.Draft != WorkOrderStatus.Assigned).ShouldBeTrue();
    }

    [Test]
    public void ShouldTreatNullOperandsAsUnequalUnlessBothNull()
    {
        WorkOrderStatus? left = null;
        WorkOrderStatus? right = null;

        (left == right).ShouldBeTrue();
        WorkOrderStatus? none = null;

        (WorkOrderStatus.Draft == none).ShouldBeFalse();
        (none == WorkOrderStatus.Draft).ShouldBeFalse();
    }

    [Test]
    public void WhenTwoSeparateInstancesShareTheSameCodeTheyShouldStillCompareEqualByValue()
    {
        var separateInstance = ObjectMother.SeparateWorkOrderStatus(
            WorkOrderStatus.Draft.Code, WorkOrderStatus.Draft.Key,
            WorkOrderStatus.Draft.FriendlyName, WorkOrderStatus.Draft.SortBy);

        ReferenceEquals(separateInstance, WorkOrderStatus.Draft).ShouldBeFalse();
        (separateInstance == WorkOrderStatus.Draft).ShouldBeTrue();
        (separateInstance != WorkOrderStatus.Draft).ShouldBeFalse();
        separateInstance.Equals(WorkOrderStatus.Draft).ShouldBeTrue();
    }

    [Test]
    public void WhenMaterializedTransientStatusShouldBehaveLikeNone()
    {
        var none = WorkOrderStatus.None;

        none.Code.ShouldBe("");
        (none == WorkOrderStatus.None).ShouldBeTrue();
        none.Equals(WorkOrderStatus.None).ShouldBeTrue();
        Should.NotThrow(none.GetHashCode);
    }

    [Test]
    public void WorkOrderStatusShouldBeFullyImmutable()
    {
        var type = typeof(WorkOrderStatus);
        var instanceProperties = type.GetProperties(BindingFlags.Public | BindingFlags.Instance);
        var instanceConstructors = type.GetMembers(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .OfType<ConstructorInfo>()
            .ToList();

        instanceProperties.Count(property => property.SetMethod is not null).ShouldBe(0);
        instanceConstructors.Count.ShouldBe(2);

        var ctor = instanceConstructors.Single(c => c.GetParameters().Length == 4);
        ctor.IsPublic.ShouldBeFalse();
        var parameters = ctor.GetParameters();
        parameters[0].ParameterType.ShouldBe(typeof(string));
        parameters[1].ParameterType.ShouldBe(typeof(string));
        parameters[2].ParameterType.ShouldBe(typeof(string));
        parameters[3].ParameterType.ShouldBe(typeof(byte));

        var emptyStateCtor = instanceConstructors.Single(c => c.GetParameters().Length == 0);
        emptyStateCtor.IsPublic.ShouldBeFalse();
    }

    [Test]
    public void WhenConstructedWithEmptyStateCtorIsEmptyShouldBeTrue()
    {
        WorkOrderStatus.None.IsEmpty.ShouldBeTrue();
        WorkOrderStatus.None.Code.ShouldBe("");

        var codeOnlyEmpty = ObjectMother.SeparateWorkOrderStatus("", "", "", 0);
        codeOnlyEmpty.Code.ShouldBe("");
        codeOnlyEmpty.IsEmpty.ShouldBeFalse();
    }

    [Test]
    public void WhenComparingTransientInstancesEqualsAndOperatorShouldAgree()
    {
        var none = WorkOrderStatus.None;
        var fromEmptyCode = WorkOrderStatus.FromCode("");

        (none == fromEmptyCode).ShouldBe(none.Equals(fromEmptyCode));
        (fromEmptyCode == none).ShouldBe(fromEmptyCode.Equals(none));
    }

    [Test]
    public void EqualStatusesShouldProduceEqualHashCodes()
    {
        var separateInstance = ObjectMother.SeparateWorkOrderStatus(
            WorkOrderStatus.Draft.Code, WorkOrderStatus.Draft.Key,
            WorkOrderStatus.Draft.FriendlyName, WorkOrderStatus.Draft.SortBy);

        WorkOrderStatus.Draft.Equals(separateInstance).ShouldBeTrue();
        WorkOrderStatus.Draft.GetHashCode().ShouldBe(separateInstance.GetHashCode());
    }

    [Test]
    public void PaddedCodeInstancesShouldBeEqualAndHashEqualToCanonicalForm()
    {
        var paddedDraft = ObjectMother.SeparateWorkOrderStatus("DRT ", "draft", "Draft", 1);

        paddedDraft.Equals(WorkOrderStatus.Draft).ShouldBeTrue();
        WorkOrderStatus.Draft.Equals(paddedDraft).ShouldBeTrue();
        (paddedDraft == WorkOrderStatus.Draft).ShouldBeTrue();
        (paddedDraft != WorkOrderStatus.Draft).ShouldBeFalse();
        paddedDraft.GetHashCode().ShouldBe(WorkOrderStatus.Draft.GetHashCode());

        var frontPadded = ObjectMother.SeparateWorkOrderStatus(" CNL", "cancelled", "Cancelled", 5);
        frontPadded.Equals(WorkOrderStatus.Cancelled).ShouldBeTrue();
        frontPadded.GetHashCode().ShouldBe(WorkOrderStatus.Cancelled.GetHashCode());
    }

    [Test]
    public void CanonicalCodeEqualityAndHashShouldBeUnchangedByRefactor()
    {
        var canonicalCopy = ObjectMother.SeparateWorkOrderStatus(
            WorkOrderStatus.Draft.Code, WorkOrderStatus.Draft.Key,
            WorkOrderStatus.Draft.FriendlyName, WorkOrderStatus.Draft.SortBy);

        canonicalCopy.Equals(WorkOrderStatus.Draft).ShouldBeTrue();
        canonicalCopy.GetHashCode().ShouldBe(WorkOrderStatus.Draft.GetHashCode());
    }

    [Test]
    public void Equals_ShouldReturnFalse_WhenOtherIsNull()
    {
        WorkOrderStatus.Draft.Equals(null).ShouldBeFalse();
    }

    [Test]
    public void Equals_ShouldReturnFalse_WhenOtherIsDifferentType()
    {
        WorkOrderStatus.Draft.Equals(new object()).ShouldBeFalse();
    }

    [Test]
    public void TypeShouldBeSealedToPreventSubclassEqualityDrift()
    {
        typeof(WorkOrderStatus).IsSealed.ShouldBeTrue();
    }

    [Test]
    public void Equals_ShouldReturnTrue_WhenCodesMatch()
    {
        WorkOrderStatus.Draft.Equals(WorkOrderStatus.Draft).ShouldBeTrue();
        WorkOrderStatus.Draft.GetHashCode().ShouldBe(WorkOrderStatus.FromCode("DRT").GetHashCode());
    }

    [Test]
    public void Equals_ShouldReturnFalse_WhenCodesDiffer()
    {
        WorkOrderStatus.Draft.Equals(WorkOrderStatus.Assigned).ShouldBeFalse();
    }
}
