using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.DataAccess.Mappings;
using NUnit.Framework;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.DataAccess.Mappings;

[TestFixture]
public class WorkOrderStatusConverterTests
{
    [Test]
    public void ShouldConvertFromDatabase_EmptyString_MapsToNone()
    {
        var converter = new WorkOrderStatusConverter();

        var result = (WorkOrderStatus)converter.ConvertFromProvider("")!;

        result.ShouldBe(WorkOrderStatus.None);
    }

    [Test]
    public void ShouldConvertFromDatabase_NcharThreePaddedSpaces_MapsToNone()
    {
        var converter = new WorkOrderStatusConverter();

        var result = (WorkOrderStatus)converter.ConvertFromProvider("   ")!;

        result.ShouldBe(WorkOrderStatus.None);
    }

    [Test]
    public void ShouldConvertToProvider_None_RoundTripsSymmetrically()
    {
        var converter = new WorkOrderStatusConverter();

        var noneAsProvider = (string)converter.ConvertToProvider(WorkOrderStatus.None)!;
        var draftAsProvider = (string)converter.ConvertToProvider(WorkOrderStatus.Draft)!;
        var roundTrippedNone = (WorkOrderStatus)converter.ConvertFromProvider(noneAsProvider)!;

        noneAsProvider.ShouldBe(string.Empty);
        draftAsProvider.ShouldBe("DRT");
        roundTrippedNone.ShouldBe(WorkOrderStatus.None);
    }
}
