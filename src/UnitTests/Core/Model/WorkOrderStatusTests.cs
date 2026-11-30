using System.Reflection;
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
        WorkOrderStatus.FromCode("DRT ").ShouldBe(WorkOrderStatus.Draft);
        WorkOrderStatus.FromCode(" DRT").ShouldBe(WorkOrderStatus.Draft);
        ReferenceEquals(WorkOrderStatus.FromCode("DRT "), WorkOrderStatus.Draft).ShouldBeTrue();
        ReferenceEquals(WorkOrderStatus.FromCode(" DRT"), WorkOrderStatus.Draft).ShouldBeTrue();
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

        json.ShouldBe("\"Complete\"");
        json.ShouldContain(original.Key);
        RoundTrip<WorkOrderStatus>(json).ShouldBe(original);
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

        (left == right).ShouldBeTrue();
        WorkOrderStatus? none = null;

        (WorkOrderStatus.Draft == none).ShouldBeFalse();
        (none == WorkOrderStatus.Draft).ShouldBeFalse();
    }

    private static T RoundTrip<T>(string json) =>
        JsonSerializer.Deserialize<T>(json)!;

    private static WorkOrderStatus SeparateDraft() =>
        new(WorkOrderStatus.Draft.Code, WorkOrderStatus.Draft.Key,
            WorkOrderStatus.Draft.FriendlyName, WorkOrderStatus.Draft.SortBy);

    private static WorkOrderStatus SeparatePadded(WorkOrderStatus canonical, string paddedCode) =>
        new(paddedCode, canonical.Key, canonical.FriendlyName, canonical.SortBy);

    [Test]
    public void WhenSeparatelyConstructedStatusHasPaddedCodeItShouldCompareAndHashLikeTheCanonicalInstance()
    {
        var paddedDraft = SeparatePadded(WorkOrderStatus.Draft, "DRT ");

        (paddedDraft == WorkOrderStatus.Draft).ShouldBeTrue();
        (paddedDraft != WorkOrderStatus.Draft).ShouldBeFalse();
        paddedDraft.Equals(WorkOrderStatus.Draft).ShouldBeTrue();
        paddedDraft.GetHashCode().ShouldBe(WorkOrderStatus.Draft.GetHashCode());

        var leadingPaddedDraft = SeparatePadded(WorkOrderStatus.Draft, " DRT");

        (leadingPaddedDraft == WorkOrderStatus.Draft).ShouldBeTrue();
        leadingPaddedDraft.Equals(WorkOrderStatus.Draft).ShouldBeTrue();
        leadingPaddedDraft.GetHashCode().ShouldBe(WorkOrderStatus.Draft.GetHashCode());

        var paddedAssigned = SeparatePadded(WorkOrderStatus.Assigned, "ASD ");

        (paddedAssigned == WorkOrderStatus.Assigned).ShouldBeTrue();
        (paddedAssigned != WorkOrderStatus.Assigned).ShouldBeFalse();
        paddedAssigned.Equals(WorkOrderStatus.Assigned).ShouldBeTrue();
        paddedAssigned.GetHashCode().ShouldBe(WorkOrderStatus.Assigned.GetHashCode());
    }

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

        var codeOnlyEmpty = SeparateEmptyCode();
        codeOnlyEmpty.Code.ShouldBe("");
        codeOnlyEmpty.IsEmpty.ShouldBeFalse();
    }

    private static WorkOrderStatus SeparateEmptyCode() =>
        new("", "", "", 0);


    [Test]
    public void WhenComparingTransientInstancesEqualsAndOperatorShouldAgree()
    {
        var none = WorkOrderStatus.None;
        var fromEmptyCode = WorkOrderStatus.FromCode("");

        (none == fromEmptyCode).ShouldBe(none.Equals(fromEmptyCode));
        (fromEmptyCode == none).ShouldBe(fromEmptyCode.Equals(none));
    }

    [Test]
    public void WhenTransientInstanceHasPaddedCodeItShouldCompareAndHashLikeTheCanonicalInstance()
    {
        var paddedCodeInstance = new WorkOrderStatus("DRT ", "Draft", "Draft", 1);

        (paddedCodeInstance == WorkOrderStatus.Draft).ShouldBeTrue();
        paddedCodeInstance.Equals(WorkOrderStatus.Draft).ShouldBeTrue();
        (paddedCodeInstance != WorkOrderStatus.Assigned).ShouldBeTrue();
        paddedCodeInstance.GetHashCode().ShouldBe(WorkOrderStatus.Draft.GetHashCode());
    }

    [Test]
    public void EqualStatusesShouldProduceEqualHashCodes()
    {
        var separateInstance = SeparateDraft();

        WorkOrderStatus.Draft.Equals(separateInstance).ShouldBeTrue();
        WorkOrderStatus.Draft.GetHashCode().ShouldBe(separateInstance.GetHashCode());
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
    public void Display_ShouldReturnFriendlyName()
    {
        WorkOrderStatus.Draft.Display.ShouldBe("Draft");
        WorkOrderStatus.None.Display.ShouldBe("");
    }

    [TestCaseSource(nameof(AllCanonicalStatuses))]
    public void Display_ShouldMatchFriendlyName_ForAllCanonicalStatuses(WorkOrderStatus status)
    {
        status.Display.ShouldBe(status.FriendlyName);
    }

    private static IEnumerable<WorkOrderStatus> AllCanonicalStatuses() =>
        WorkOrderStatus.GetAllItems().Append(WorkOrderStatus.None);

    [Test]
    public void IsEmpty_ShouldBeTrue_ForNone()
    {
        WorkOrderStatus.None.IsEmpty.ShouldBeTrue();
        WorkOrderStatus.Draft.IsEmpty.ShouldBeFalse();
    }

    [Test]
    public void ToString_ShouldReturnFriendlyName()
    {
        WorkOrderStatus.InProgress.ToString().ShouldBe("In Progress");
        WorkOrderStatus.None.ToString().ShouldBe("");
    }

    [Test]
    public void WhenSerializingAndDeserializingNoneShouldRoundTripToNone()
    {
        var original = WorkOrderStatus.None;
        var json = JsonSerializer.Serialize(original);

        json.ShouldBe("\"\"");
        var deserialized = JsonSerializer.Deserialize<WorkOrderStatus>(json);

        deserialized.ShouldBe(original);
        ReferenceEquals(deserialized, original).ShouldBeTrue();
    }

    [TestCaseSource(nameof(AllNonNoneStatuses))]
    public void ShouldSerializeNonNoneStatusesWithUnchangedKeyWireFormat(WorkOrderStatus status)
    {
        var statusJson = JsonSerializer.Serialize(status);
        var keyJson = JsonSerializer.Serialize(status.Key);

        statusJson.ShouldBe(keyJson);

        var deserialized = JsonSerializer.Deserialize<WorkOrderStatus>(statusJson);

        ReferenceEquals(deserialized, status).ShouldBeTrue();
    }

    private static IEnumerable<WorkOrderStatus> AllNonNoneStatuses() =>
        WorkOrderStatus.GetAllItems();

    [Test]
    public void ShouldSerializeNoneAsEmptyJsonStringAndRoundTripToNone()
    {
        var original = WorkOrderStatus.None;

        var json = JsonSerializer.Serialize(original);

        json.ShouldBe("\"\"");

        var deserialized = JsonSerializer.Deserialize<WorkOrderStatus>(json);

        ReferenceEquals(deserialized, WorkOrderStatus.None).ShouldBeTrue();
    }

    [Test]
    public void FromCode_ShouldResolveEmptyStringToNone()
    {
        WorkOrderStatus.FromCode("").ShouldBe(WorkOrderStatus.None);
        WorkOrderStatus.FromCode("   ").ShouldBe(WorkOrderStatus.None);
    }

    [Test]
    public void FromKey_ShouldResolveEmptyStringToNone()
    {
        WorkOrderStatus.FromKey("").ShouldBe(WorkOrderStatus.None);
    }

    [Test]
    public void FromKey_ShouldTrimWhitespaceBeforeLookup()
    {
        ReferenceEquals(WorkOrderStatus.FromKey(" draft "), WorkOrderStatus.Draft).ShouldBeTrue();
        WorkOrderStatus.FromKey("\tINPROGRESS\n").ShouldBe(WorkOrderStatus.InProgress);
        WorkOrderStatus.FromKey("   ").ShouldBe(WorkOrderStatus.None);
    }
}
