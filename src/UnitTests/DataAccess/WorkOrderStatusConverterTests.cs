using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.DataAccess.Mappings;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.DataAccess;

[TestFixture]
public class WorkOrderStatusConverterTests
{
    [Test]
    public void ShouldRoundTripNone_EmptyCodePersistsAndReadsBackToNone()
    {
        var converter = new WorkOrderStatusConverter();

        // Write path: None's Code is "" and that is what gets persisted.
        var providerValue = converter.ConvertToProvider(WorkOrderStatus.None);
        providerValue.ShouldBe("");

        // Read path: "" must resolve back to the canonical None (via FromCode), not to a
        // lookup that skips None.
        var roundTripped = converter.ConvertFromProvider("");
        ReferenceEquals(roundTripped, WorkOrderStatus.None).ShouldBeTrue();
        roundTripped.ShouldBe(WorkOrderStatus.None);
    }

    [Test]
    public void ShouldRoundTripNcharPaddedNone_TrailingSpacesFromNchar3ResolveToNone()
    {
        var converter = new WorkOrderStatusConverter();

        // SQL Server nchar(3) surfaces the empty value as three pad spaces on read.
        var roundTripped = converter.ConvertFromProvider("   ");
        ReferenceEquals(roundTripped, WorkOrderStatus.None).ShouldBeTrue();
    }

    [TestCaseSource(nameof(AllPopulatedStatuses))]
    public void ShouldRoundTripPopulatedStatusByCode(WorkOrderStatus status)
    {
        var converter = new WorkOrderStatusConverter();

        var providerValue = converter.ConvertToProvider(status);
        providerValue.ShouldBe(status.Code);

        var roundTripped = converter.ConvertFromProvider(status.Code);
        ReferenceEquals(roundTripped, status).ShouldBeTrue();

        // nchar(3) pad on read must still resolve to the same canonical instance.
        var padded = status.Code.PadRight(3, ' ');
        ReferenceEquals(converter.ConvertFromProvider(padded), status).ShouldBeTrue();
    }

    [Test]
    public void StatusChangeMap_ShouldMarkFromStatusAndToStatusRequiredWithMaxLength3()
    {
        var model = BuildStatusChangeModel();
        var entityType = model.FindEntityType(typeof(WorkOrderStatusChange))!;

        // Required-ness for a reference-typed CLR property is expressed as IsNullable == false.
        var fromStatus = entityType.FindProperty(nameof(WorkOrderStatusChange.FromStatus))!;
        fromStatus.IsNullable.ShouldBeFalse();
        fromStatus.GetMaxLength().ShouldBe(3);

        var toStatus = entityType.FindProperty(nameof(WorkOrderStatusChange.ToStatus))!;
        toStatus.IsNullable.ShouldBeFalse();
        toStatus.GetMaxLength().ShouldBe(3);
    }

    [Test]
    public void StatusChangeMap_FromStatus_ShouldExposeWorkOrderStatusClrTypeWithMaxLength3()
    {
        var property = FindStatusProperty(nameof(WorkOrderStatusChange.FromStatus));
        // The CLR type stays WorkOrderStatus; the converter maps it to the nchar(3) string store type.
        property.ClrType.ShouldBe(typeof(WorkOrderStatus));
        property.GetMaxLength().ShouldBe(3);
    }

    [Test]
    public void StatusChangeMap_ToStatus_ShouldExposeWorkOrderStatusClrTypeWithMaxLength3()
    {
        var property = FindStatusProperty(nameof(WorkOrderStatusChange.ToStatus));
        property.ClrType.ShouldBe(typeof(WorkOrderStatus));
        property.GetMaxLength().ShouldBe(3);
    }

    private static IProperty FindStatusProperty(string propertyName)
    {
        var model = BuildStatusChangeModel();
        var entityType = model.FindEntityType(typeof(WorkOrderStatusChange))!;
        return entityType.FindProperty(propertyName)!;
    }

    private static IEnumerable<WorkOrderStatus> AllPopulatedStatuses() =>
        WorkOrderStatus.GetAllItems();

    private static IModel BuildStatusChangeModel()
    {
        var context = new StatusChangeModelContext();
        return context.Model;
    }

    /// <summary>
    /// Minimal in-test context that applies the real <see cref="WorkOrderStatusChangeMap"/> so the
    /// final model's property metadata (required / MaxLength) can be asserted without a database.
    /// </summary>
    private sealed class StatusChangeModelContext : DbContext
    {
        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            optionsBuilder.UseSqlite("Data Source=:memory:");
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            new WorkOrderStatusChangeMap().Map(modelBuilder);
            // WorkOrderStatusChange.ChangedBy navigates to Employee; register a bare Employee so
            // the navigation target resolves without pulling in Role.
            modelBuilder.Entity<Employee>().HasKey(e => e.Id);
            modelBuilder.Entity<Employee>().Ignore(e => e.Roles);
        }
    }
}
