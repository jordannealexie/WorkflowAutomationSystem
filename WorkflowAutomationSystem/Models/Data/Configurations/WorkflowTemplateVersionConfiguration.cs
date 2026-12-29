using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WorkflowAutomationSystem.Models;

namespace WorkflowAutomationSystem.Data.Configurations;

public class WorkflowTemplateVersionConfiguration : IEntityTypeConfiguration<WorkflowTemplateVersion>
{
    public void Configure(EntityTypeBuilder<WorkflowTemplateVersion> builder)
    {
        builder.HasOne(v => v.WorkflowTemplate)
            .WithMany(t => t.Versions)
            .HasForeignKey(v => v.WorkflowTemplateId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(v => new { v.WorkflowTemplateId, v.VersionNumber }).IsUnique();
    }
}