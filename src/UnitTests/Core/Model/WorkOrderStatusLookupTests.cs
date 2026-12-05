using System;
using System.Linq;
using ClearMeasure.Bootcamp.Core.Model;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.Core.Model;

[TestFixture]
public class WorkOrderStatusLookupTests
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

    [TestCaseSource(nameof(ParsableKeys))]
    public void CanParseOnKey(string key, WorkOrderStatus expected)
    {
        WorkOrderStatus.FromKey(key).ShouldBe(expected);
    }

    private static IEnumerable<TestCaseData> ParsableKeys()
    {
        yield return new TestCaseData("draft", WorkOrderStatus.Draft);
        yield return new TestCaseData("assigned", WorkOrderStatus.Assigned);
        yield return new TestCaseData("inprogress", WorkOrderStatus.InProgress);
        yield return new TestCaseData("complete", WorkOrderStatus.Complete);
    }

    [TestCaseSource(nameof(LookupCodes))]
    public void FromCode_ShouldResolveExactPaddedAndTrimmedCodesToTheCanonicalInstance(string code, WorkOrderStatus expected)
    {
        var status = WorkOrderStatus.FromCode(code);

        status.ShouldBe(expected);
        ReferenceEquals(status, expected).ShouldBeTrue();
    }

    private static IEnumerable<TestCaseData> LookupCodes()
    {
        yield return new TestCaseData("DRT", WorkOrderStatus.Draft);
        yield return new TestCaseData("DRT ", WorkOrderStatus.Draft);
        yield return new TestCaseData("DRT  ", WorkOrderStatus.Draft);
        yield return new TestCaseData(" DRT", WorkOrderStatus.Draft);
        yield return new TestCaseData("  DRT  ", WorkOrderStatus.Draft);
        yield return new TestCaseData("ASD", WorkOrderStatus.Assigned);
        yield return new TestCaseData("ASD ", WorkOrderStatus.Assigned);
        yield return new TestCaseData("\tASD\n", WorkOrderStatus.Assigned);
        yield return new TestCaseData("CNL", WorkOrderStatus.Cancelled);
        yield return new TestCaseData(" CNL", WorkOrderStatus.Cancelled);
        yield return new TestCaseData(" CNL ", WorkOrderStatus.Cancelled);
    }

    [Test]
    public void FromCode_ShouldRejectUnknownCode()
    {
        Should.Throw<ArgumentOutOfRangeException>(() => WorkOrderStatus.FromCode("BAD"));
    }

    [Test]
    public void FromCode_ShouldThrowWithExactMessage_WhenCodeIsUnknown()
    {
        var ex = Should.Throw<ArgumentOutOfRangeException>(() => WorkOrderStatus.FromCode("BAD"));

        ex.Message.ShouldBe("CODE 'BAD' is not a valid code for WorkOrderStatus (Parameter 'code')");
    }

    [Test]
    public void FromCode_ShouldThrow_WhenCodeIsNull()
    {
        var ex = Should.Throw<ArgumentNullException>(() => WorkOrderStatus.FromCode(null!));
        ex.ParamName.ShouldBe("code");
    }

    [Test]
    public void FromCode_ShouldResolveEmptyStringToNone()
    {
        WorkOrderStatus.FromCode("").ShouldBe(WorkOrderStatus.None);
        WorkOrderStatus.FromCode("   ").ShouldBe(WorkOrderStatus.None);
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

    [TestCaseSource(nameof(AllCanonicalStatuses))]
    public void ToString_ShouldDelegateToDisplay_ForAllCanonicalStatuses(WorkOrderStatus status)
    {
        status.ToString().ShouldBe(status.Display);
    }
}
