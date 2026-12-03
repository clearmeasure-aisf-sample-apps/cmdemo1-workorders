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

    [TestCaseSource(nameof(AllCanonicalStatuses))]
    public void WhenSeparateInstancesShareTheSameCodeTheyShouldCompareEqualByValueAndProduceEqualHashCodes(WorkOrderStatus source)
    {
        var separateInstance = ObjectMother.SeparateWorkOrderStatus(
            source.Code, source.Key, source.FriendlyName, source.SortBy);

        ReferenceEquals(separateInstance, source).ShouldBeFalse();
        (separateInstance == source).ShouldBeTrue();
        (separateInstance != source).ShouldBeFalse();
        separateInstance.Equals(source).ShouldBeTrue();
        source.Equals(separateInstance).ShouldBeTrue();
        separateInstance.GetHashCode().ShouldBe(source.GetHashCode());
    }

    [Test]
    public void ShouldConsiderInstancesEqualWhenOnlyNormalizedCodeMatches()
    {
        var first = ObjectMother.SeparateWorkOrderStatus("DRT", "draft", "Draft", 1);
        var second = ObjectMother.SeparateWorkOrderStatus("DRT", "drt-key", "Draft Status", 2);
        var padded = ObjectMother.SeparateWorkOrderStatus("DRT ", "draft", "Draft", 1);

        first.Equals(second).ShouldBeTrue();
        (first == second).ShouldBeTrue();
        first.GetHashCode().ShouldBe(second.GetHashCode());
        padded.Equals(WorkOrderStatus.Draft).ShouldBeTrue();
        (padded == WorkOrderStatus.Draft).ShouldBeTrue();
        padded.GetHashCode().ShouldBe(WorkOrderStatus.Draft.GetHashCode());
    }

    private static IEnumerable<WorkOrderStatus> AllCanonicalStatuses() =>
        WorkOrderStatus.GetAllItems();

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
