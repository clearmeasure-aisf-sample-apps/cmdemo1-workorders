using System.Text.Json;
using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.UnitTests.Core.Queries;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.Core.Model;

[TestFixture]
public class WorkOrderStatusTests
{
    [Test]
    public void ShouldListAllStatuses()
    {
        var statuses = WorkOrderStatus.GetAllItems();

        statuses.Count.ShouldBe(5);
        statuses[0].ShouldBe(WorkOrderStatus.Draft);
        statuses[1].ShouldBe(WorkOrderStatus.Assigned);
        statuses[2].ShouldBe(WorkOrderStatus.InProgress);
        statuses[3].ShouldBe(WorkOrderStatus.Complete);
        statuses[4].ShouldBe(WorkOrderStatus.Cancelled);
    }

    [Test]
    public void CanParseOnKey()
    {
        var draft = WorkOrderStatus.FromKey("draft");
        draft.ShouldBe(WorkOrderStatus.Draft);

        var assigned = WorkOrderStatus.FromKey("assigned");
        assigned.ShouldBe(WorkOrderStatus.Assigned);

        var inprogress = WorkOrderStatus.FromKey("inprogress");
        inprogress.ShouldBe(WorkOrderStatus.InProgress);

        var complete = WorkOrderStatus.FromKey("complete");
        complete.ShouldBe(WorkOrderStatus.Complete);
    }

    [Test]
    public void FromCode_ShouldMatchExactAndNcharPaddedCodes()
    {
        WorkOrderStatus.FromCode("ASD").ShouldBe(WorkOrderStatus.Assigned);
        WorkOrderStatus.FromCode("ASD ").ShouldBe(WorkOrderStatus.Assigned);
        WorkOrderStatus.FromCode(" CNL").ShouldBe(WorkOrderStatus.Cancelled);
        WorkOrderStatus.FromCode("CNL").ShouldBe(WorkOrderStatus.Cancelled);
        WorkOrderStatus.FromCode("DRT").ShouldBe(WorkOrderStatus.Draft);
        WorkOrderStatus.FromCode("DRT  ").ShouldBe(WorkOrderStatus.Draft);
    }

    [Test]
    public void FromCode_ShouldTrimWhitespaceBeforeLookup()
    {
        WorkOrderStatus.FromCode("  DRT  ").ShouldBe(WorkOrderStatus.Draft);
        WorkOrderStatus.FromCode("\tASD\n").ShouldBe(WorkOrderStatus.Assigned);
        WorkOrderStatus.FromCode(" CNL ").ShouldBe(WorkOrderStatus.Cancelled);
    }

    [Test]
    public void FromCode_ShouldRejectUnknownCode()
    {
        Should.Throw<ArgumentOutOfRangeException>(() => WorkOrderStatus.FromCode("BAD"));
    }

    [Test]
    public void ShouldBeRemotable()
    {
        RemotableRequestTests.AssertRemotable(WorkOrderStatus.Draft);
    }

    [Test]
    public void ShouldSerializeAndDeserializeWithJsonUsingKey()
    {
        var original = WorkOrderStatus.Complete;
        var json = JsonSerializer.Serialize(original);
        var deserialized = JsonSerializer.Deserialize<WorkOrderStatus>(json);

        deserialized.ShouldBe(original);
        json.ShouldContain(original.Key);
    }

    [Test]
    public void WorkOrderShouldSerializeCorrectly()
    {
        var workOrder = ObjectMother.Faker<WorkOrder>();
        workOrder.Status = WorkOrderStatus.Complete;
        workOrder.Number = "123";

        var json = JsonSerializer.Serialize(workOrder);
        var deserialized = JsonSerializer.Deserialize<WorkOrder>(json);

        deserialized!.Status.ShouldBe(workOrder.Status);
    }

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
        WorkOrderStatus? draft = DraftOrNull(false);

        (left == right).ShouldBeTrue();
        // ReSharper disable once ConditionIsAlwaysTrueOrFalseAccordingToNullableAPIContract -- exercises WorkOrderStatus? operator== with non-null value; analyzer proves non-null despite runtime-null branch in DraftOrNull
        (draft == null).ShouldBeFalse();
        // ReSharper disable once ConditionIsAlwaysTrueOrFalseAccordingToNullableAPIContract -- same
        (null == draft).ShouldBeFalse();
    }

    private static WorkOrderStatus? DraftOrNull(bool returnNull) =>
        returnNull ? null : WorkOrderStatus.Draft;

    private static WorkOrderStatus SeparateDraft() =>
        new(WorkOrderStatus.Draft.Code, WorkOrderStatus.Draft.Key,
            WorkOrderStatus.Draft.FriendlyName, WorkOrderStatus.Draft.SortBy);

    [Test]
    public void WhenComparingRoundTrippedJsonStatusShouldReturnCanonicalInstanceEqualByValue()
    {
        var original = WorkOrderStatus.Complete;
        var json = JsonSerializer.Serialize(original);
        var deserialized = JsonSerializer.Deserialize<WorkOrderStatus>(json);

        ReferenceEquals(deserialized, original).ShouldBeTrue();
        (deserialized == original).ShouldBeTrue();
    }

    [Test]
    public void WhenTwoSeparateInstancesShareTheSameCodeTheyShouldStillCompareEqualByValue()
    {
        var separateInstance = SeparateDraft();

        ReferenceEquals(separateInstance, WorkOrderStatus.Draft).ShouldBeFalse();
        (separateInstance == WorkOrderStatus.Draft).ShouldBeTrue();
        (separateInstance != WorkOrderStatus.Draft).ShouldBeFalse();
        separateInstance.Equals(WorkOrderStatus.Draft).ShouldBeTrue();
    }

    [Test]
    public void ShouldNotThrowWhenComparingAnInstanceWithNullCodeFromTheParameterlessConstructor()
    {
        var uninitialized = new WorkOrderStatus();

        Should.NotThrow(() => _ = uninitialized == WorkOrderStatus.Draft);
        Should.NotThrow(() => _ = WorkOrderStatus.Draft == uninitialized);
        (uninitialized == WorkOrderStatus.Draft).ShouldBeFalse();
        (uninitialized != WorkOrderStatus.Draft).ShouldBeTrue();
    }

    [Test]
    public void ShouldNotConsiderTwoSeparateUninitializedInstancesEqual()
    {
        var first = new WorkOrderStatus();
        var second = new WorkOrderStatus();

        ReferenceEquals(first, second).ShouldBeFalse();
        Should.NotThrow(() => _ = first == second);
        (first == second).ShouldBeFalse();
        (first != second).ShouldBeTrue();
    }

    [Test]
    public void ShouldConsiderAnUninitializedInstanceEqualToItselfByReference()
    {
        var uninitialized = new WorkOrderStatus();
        var sameInstance = uninitialized;

#pragma warning disable CS1718 // Comparison made to same variable is intentional here
        (uninitialized == sameInstance).ShouldBeTrue();
        (uninitialized != sameInstance).ShouldBeFalse();
#pragma warning restore CS1718
    }

    [Test]
    public void ShouldNotThrowWhenCallingEqualsOnAnInstanceWithNullCode()
    {
        var uninitialized = new WorkOrderStatus();

        Should.NotThrow(() => uninitialized.Equals(WorkOrderStatus.Draft));
        Should.NotThrow(() => WorkOrderStatus.Draft.Equals(uninitialized));
        uninitialized.Equals(WorkOrderStatus.Draft).ShouldBeFalse();
        WorkOrderStatus.Draft.Equals(uninitialized).ShouldBeFalse();
    }

    [Test]
    public void ShouldNotThrowWhenCallingGetHashCodeOnAnInstanceWithNullCode()
    {
        var uninitialized = new WorkOrderStatus();

        Should.NotThrow(uninitialized.GetHashCode);
    }

    [Test]
    public void WhenComparingTwoUninitializedInstancesEqualsShouldAgreeWithOperator()
    {
        var first = new WorkOrderStatus();
        var second = new WorkOrderStatus();

        (first == second).ShouldBeFalse();
        first.Equals(second).ShouldBeFalse();
        (first == second).ShouldBe(first.Equals(second));
    }

    [Test]
    public void ShouldAgreeBetweenEqualsOperatorForEveryCombinationOfNullAndNonNullCode()
    {
        var uninitialized = new WorkOrderStatus();
        var separateInstance = SeparateDraft();

        (WorkOrderStatus.Draft == separateInstance).ShouldBe(WorkOrderStatus.Draft.Equals(separateInstance));
        (WorkOrderStatus.Draft == uninitialized).ShouldBe(WorkOrderStatus.Draft.Equals(uninitialized));
        (uninitialized == WorkOrderStatus.Draft).ShouldBe(uninitialized.Equals(WorkOrderStatus.Draft));
        var same = uninitialized;
        same.Equals(uninitialized).ShouldBeTrue();
        ReferenceEquals(same, uninitialized).ShouldBeTrue();
    }

    [Test]
    public void EqualStatusesShouldProduceEqualHashCodes()
    {
        var separateInstance = SeparateDraft();

        WorkOrderStatus.Draft.Equals(separateInstance).ShouldBeTrue();
        WorkOrderStatus.Draft.GetHashCode().ShouldBe(separateInstance.GetHashCode());
    }

    [Test]
    public void ShouldNotThrowWhenUsingAnInstanceWithNullCodeAsADictionaryKey()
    {
        var uninitialized = new WorkOrderStatus();

        Should.NotThrow(() =>
        {
            var dictionary = new Dictionary<WorkOrderStatus, string> { { uninitialized, "value" } };
            dictionary.ContainsKey(uninitialized).ShouldBeTrue();
        });
    }

    [Test]
    public void ShouldNotThrowWhenCallingIsEmptyOnAnInstanceWithNullCode()
    {
        var uninitialized = new WorkOrderStatus();

        Should.NotThrow(uninitialized.IsEmpty);
        uninitialized.IsEmpty().ShouldBeFalse();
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

    [TestCaseSource(nameof(AllStatuses))]
    public void FromCode_ShouldReturnCanonicalSingleton_ForEveryStatus(WorkOrderStatus status)
    {
        ReferenceEquals(WorkOrderStatus.FromCode(status.Code), status).ShouldBeTrue();
        status.Code.Length.ShouldBe(3);
    }

    private static IEnumerable<WorkOrderStatus> AllStatuses() => WorkOrderStatus.GetAllItems();

    [Test]
    public void FromCode_ShouldThrow_WhenCodeIsNull()
    {
        var ex = Should.Throw<ArgumentNullException>(() => WorkOrderStatus.FromCode(null!));
        ex.ParamName.ShouldBe("code");
    }

    [Test]
    public void FromKey_ShouldThrow_WhenKeyIsNull()
    {
        Should.Throw<ArgumentNullException>(() => WorkOrderStatus.FromKey(null));
    }

    [Test]
    public void FromKey_ShouldRejectFriendlyName()
    {
        Should.Throw<ArgumentOutOfRangeException>(() => WorkOrderStatus.FromKey("In Progress"));
    }

    [Test]
    public void FromKey_ShouldAcceptLowercaseAndUppercaseKeys()
    {
        WorkOrderStatus.FromKey("inprogress").ShouldBe(WorkOrderStatus.InProgress);
        WorkOrderStatus.FromKey("INPROGRESS").ShouldBe(WorkOrderStatus.InProgress);
    }

    [Test]
    public void IsEmpty_ShouldBeTrue_ForNone()
    {
        WorkOrderStatus.None.IsEmpty().ShouldBeTrue();
        WorkOrderStatus.Draft.IsEmpty().ShouldBeFalse();
    }

    [Test]
    public void ToString_ShouldReturnFriendlyName()
    {
        WorkOrderStatus.InProgress.ToString().ShouldBe("In Progress");
    }

    [TestCaseSource(nameof(AllStatuses))]
    public void Singletons_ShouldExposeStableCodeKeyFriendlyName_And_NonEmpty_WhenStatusIsASingleton(WorkOrderStatus status)
    {
        status.Code.Length.ShouldBe(3);
        status.Code.ShouldNotBeEmpty();
        status.Key.ShouldNotBeEmpty();
        status.FriendlyName.ShouldNotBeEmpty();
        status.IsEmpty().ShouldBeFalse();
    }

    [Test]
    public void SortBy_ShouldStrictlyIncreaseInListOrder()
    {
        var statuses = WorkOrderStatus.GetAllItems();

        WorkOrderStatus.None.IsEmpty().ShouldBeTrue();
        ((int)statuses[0].SortBy).ShouldBeGreaterThan(0);
        ((int)statuses[0].SortBy).ShouldBeLessThan((int)statuses[1].SortBy);
        ((int)statuses[1].SortBy).ShouldBeLessThan((int)statuses[2].SortBy);
        ((int)statuses[2].SortBy).ShouldBeLessThan((int)statuses[3].SortBy);
        ((int)statuses[3].SortBy).ShouldBeLessThan((int)statuses[4].SortBy);
    }
}