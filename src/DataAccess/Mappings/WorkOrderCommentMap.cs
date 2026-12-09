using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.Core.Model.FieldRules;
using Microsoft.EntityFrameworkCore;

namespace ClearMeasure.Bootcamp.DataAccess.Mappings;

public class WorkOrderCommentMap : IEntityFrameworkMapping
{
    public void Map(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<WorkOrderComment>(entity =>
        {
            entity.ToTable("WorkOrderComment", "dbo");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).IsRequired().ValueGeneratedNever();
            entity.Property(e => e.WorkOrderId).IsRequired();
            entity.Property(e => e.AuthorEmployeeId).IsRequired();
            entity.Property(e => e.Text).IsRequired().HasMaxLength(WorkOrderCommentRule.MaxLength);
            entity.Property(e => e.CreatedDate).IsRequired();

            entity.HasOne<WorkOrder>()
                .WithMany()
                .HasForeignKey(e => e.WorkOrderId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.Author)
                .WithMany()
                .HasForeignKey(e => e.AuthorEmployeeId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
