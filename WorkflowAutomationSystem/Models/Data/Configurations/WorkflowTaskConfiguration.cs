using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WorkflowAutomationSystem.Models;

namespace WorkflowAutomationSystem.Data.Configurations;

public class WorkflowTaskConfiguration : IEntityTypeConfiguration<WorkflowTask>
{
    public void Configure(EntityTypeBuilder<WorkflowTask> builder)
    {
        builder.Property(t => t.Title).HasMaxLength(250).IsRequired();
        builder.Property(t => t.Description).HasMaxLength(2000);
        builder.Property(t => t.ProcessingNotes).HasMaxLength(2000);
        builder.Property(t => t.RowVersion).IsRowVersion();

        builder.HasOne(t => t.WorkflowRequest)
            .WithMany(r => r.Tasks)
            .HasForeignKey(t => t.WorkflowRequestId)
            .OnDelete(DeleteBehavior.Cascade);

        // Changed from SetNull to Restrict to avoid SQL Server multiple cascade paths
        // (WorkflowRequest -> WorkflowStepInstance -> WorkflowTask would create two paths).
        builder.HasOne(t => t.WorkflowStepInstance)
            .WithOne(s => s.Task)
            .HasForeignKey<WorkflowTask>(t => t.WorkflowStepInstanceId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(t => t.AssignedToUser)
            .WithMany(u => u.AssignedTasks)
            .HasForeignKey(t => t.AssignedToUserId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(t => t.Department)
            .WithMany(d => d.Tasks)
            .HasForeignKey(t => t.DepartmentId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}