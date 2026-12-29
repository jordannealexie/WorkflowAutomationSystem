using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WorkflowAutomationSystem.Models;

namespace WorkflowAutomationSystem.Data.Configurations;

public class ApprovalDecisionConfiguration : IEntityTypeConfiguration<ApprovalDecision>
{
    public void Configure(EntityTypeBuilder<ApprovalDecision> builder)
    {
        builder.Property(d => d.Comments).HasMaxLength(2000);

        builder.HasOne(d => d.WorkflowStepInstance)
            .WithOne(s => s.ApprovalDecision)
            .HasForeignKey<ApprovalDecision>(d => d.WorkflowStepInstanceId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(d => d.DecidedByUser)
            .WithMany(u => u.ApprovalDecisions)
            .HasForeignKey(d => d.DecidedByUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}