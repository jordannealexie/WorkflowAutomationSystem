using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WorkflowAutomationSystem.Models;

namespace WorkflowAutomationSystem.Data.Configurations;

public class WorkflowStepInstanceConfiguration : IEntityTypeConfiguration<WorkflowStepInstance>
{
    public void Configure(EntityTypeBuilder<WorkflowStepInstance> builder)
    {
        builder.Property(s => s.RowVersion).IsRowVersion();

        builder.HasOne(s => s.WorkflowRequest)
            .WithMany(r => r.StepInstances)
            .HasForeignKey(s => s.WorkflowRequestId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(s => s.WorkflowStepDefinition)
            .WithMany()
            .HasForeignKey(s => s.WorkflowStepDefinitionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(s => s.AssignedToUser)
            .WithMany()
            .HasForeignKey(s => s.AssignedToUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}