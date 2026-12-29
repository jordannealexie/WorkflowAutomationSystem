using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WorkflowAutomationSystem.Models;

namespace WorkflowAutomationSystem.Data.Configurations;

public class WorkflowRequestConfiguration : IEntityTypeConfiguration<WorkflowRequest>
{
    public void Configure(EntityTypeBuilder<WorkflowRequest> builder)
    {
        builder.Property(r => r.RequestNumber).HasMaxLength(50).IsRequired();
        builder.HasIndex(r => r.RequestNumber).IsUnique();

        builder.Property(r => r.Title).HasMaxLength(250).IsRequired();
        builder.Property(r => r.Description).HasMaxLength(4000);

        builder.Property(r => r.RowVersion).IsRowVersion();

        builder.HasOne(r => r.WorkflowTemplateVersion)
            .WithMany(v => v.Requests)
            .HasForeignKey(r => r.WorkflowTemplateVersionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(r => r.Requester)
            .WithMany(u => u.Requests)
            .HasForeignKey(r => r.RequesterId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(r => r.Department)
            .WithMany(d => d.Requests)
            .HasForeignKey(r => r.DepartmentId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}