using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WorkflowAutomationSystem.Models;

namespace WorkflowAutomationSystem.Data.Configurations;

public class WorkflowStepDefinitionConfiguration : IEntityTypeConfiguration<WorkflowStepDefinition>
{
    public void Configure(EntityTypeBuilder<WorkflowStepDefinition> builder)
    {
        builder.Property(s => s.Name).HasMaxLength(200).IsRequired();
        builder.Property(s => s.AssignedRole).HasMaxLength(100);
        builder.Property(s => s.Instructions).HasMaxLength(1000);

        builder.HasOne(s => s.WorkflowTemplateVersion)
            .WithMany(v => v.Steps)
            .HasForeignKey(s => s.WorkflowTemplateVersionId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(s => s.AssignedUser)
            .WithMany()
            .HasForeignKey(s => s.AssignedUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(s => new { s.WorkflowTemplateVersionId, s.Order }).IsUnique();
    }
}