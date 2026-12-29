using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WorkflowAutomationSystem.Models;

namespace WorkflowAutomationSystem.Data.Configurations;

public class WorkflowHistoryConfiguration : IEntityTypeConfiguration<WorkflowHistory>
{
    public void Configure(EntityTypeBuilder<WorkflowHistory> builder)
    {
        builder.Property(h => h.Action).HasMaxLength(150).IsRequired();
        builder.Property(h => h.PreviousStatus).HasMaxLength(50);
        builder.Property(h => h.NewStatus).HasMaxLength(50);
        builder.Property(h => h.Comments).HasMaxLength(2000);

        builder.HasOne(h => h.WorkflowRequest)
            .WithMany(r => r.History)
            .HasForeignKey(h => h.WorkflowRequestId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(h => h.PerformedByUser)
            .WithMany()
            .HasForeignKey(h => h.PerformedByUserId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}