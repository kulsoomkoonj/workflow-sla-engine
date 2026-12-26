using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WorkflowSlaEngine.Domain.Entities;

namespace WorkflowSlaEngine.Infrastructure.Persistence.Configurations;

public sealed class ApplicationUserConfiguration : IEntityTypeConfiguration<ApplicationUser>
{
    public void Configure(EntityTypeBuilder<ApplicationUser> builder)
    {
        builder.Property(x => x.DisplayName).HasMaxLength(120).IsRequired();
        builder.HasIndex(x => x.UserName).IsUnique();
    }
}

public sealed class WorkflowTemplateConfiguration : IEntityTypeConfiguration<WorkflowTemplate>
{
    public void Configure(EntityTypeBuilder<WorkflowTemplate> builder)
    {
        builder.ToTable("workflow_templates");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Name).HasMaxLength(120).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(2000).IsRequired();
        builder.Property(x => x.Category).HasMaxLength(80).IsRequired();
        builder.HasIndex(x => x.Name);
        builder.HasMany(x => x.Stages).WithOne(x => x.Template).HasForeignKey(x => x.TemplateId).OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(x => x.Requests).WithOne(x => x.Template).HasForeignKey(x => x.TemplateId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class WorkflowStageDefinitionConfiguration : IEntityTypeConfiguration<WorkflowStageDefinition>
{
    public void Configure(EntityTypeBuilder<WorkflowStageDefinition> builder)
    {
        builder.ToTable("workflow_stage_definitions");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Name).HasMaxLength(120).IsRequired();
        builder.Property(x => x.Instructions).HasMaxLength(2000);
        builder.Property(x => x.RequiredRole).HasMaxLength(40).IsRequired();
        builder.HasIndex(x => new { x.TemplateId, x.SortOrder }).IsUnique();
    }
}

public sealed class WorkflowRequestConfiguration : IEntityTypeConfiguration<WorkflowRequest>
{
    public void Configure(EntityTypeBuilder<WorkflowRequest> builder)
    {
        builder.ToTable("workflow_requests");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.RequestNumber).HasMaxLength(32).IsRequired();
        builder.HasIndex(x => x.RequestNumber).IsUnique();
        builder.Property(x => x.Title).HasMaxLength(160).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(4000).IsRequired();
        builder.Property(x => x.BusinessJustification).HasMaxLength(4000).IsRequired();
        builder.Property(x => x.CostCenter).HasMaxLength(40);
        builder.Property(x => x.PayloadJson).HasColumnType("jsonb");
        builder.Property(x => x.Amount).HasPrecision(18, 2);
        builder.Property(x => x.ConcurrencyStamp).IsConcurrencyToken();
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(32);
        builder.Property(x => x.Priority).HasConversion<string>().HasMaxLength(32);
        builder.HasOne(x => x.Requester).WithMany().HasForeignKey(x => x.RequesterId).OnDelete(DeleteBehavior.Restrict);
        builder.HasMany(x => x.Stages).WithOne(x => x.Request).HasForeignKey(x => x.RequestId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(x => x.Status);
        builder.HasIndex(x => x.RequesterId);
    }
}

public sealed class RequestStageConfiguration : IEntityTypeConfiguration<RequestStage>
{
    public void Configure(EntityTypeBuilder<RequestStage> builder)
    {
        builder.ToTable("request_stages");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Name).HasMaxLength(120).IsRequired();
        builder.Property(x => x.Instructions).HasMaxLength(2000);
        builder.Property(x => x.RequiredRole).HasMaxLength(40).IsRequired();
        builder.Property(x => x.DecisionByDisplayName).HasMaxLength(120);
        builder.Property(x => x.DecisionRationale).HasMaxLength(2000);
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(32);
        builder.Property(x => x.Decision).HasConversion<string>().HasMaxLength(32);
        builder.Property(x => x.ConcurrencyStamp).IsConcurrencyToken();
        builder.HasIndex(x => new { x.RequestId, x.SortOrder }).IsUnique();
        builder.HasIndex(x => new { x.Status, x.DueAt });
    }
}

public sealed class AuditEventConfiguration : IEntityTypeConfiguration<AuditEvent>
{
    public void Configure(EntityTypeBuilder<AuditEvent> builder)
    {
        builder.ToTable("audit_events");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.ActorDisplayName).HasMaxLength(120).IsRequired();
        builder.Property(x => x.EntityType).HasMaxLength(80).IsRequired();
        builder.Property(x => x.Summary).HasMaxLength(500).IsRequired();
        builder.Property(x => x.DetailsJson).HasColumnType("jsonb");
        builder.Property(x => x.CorrelationId).HasMaxLength(64);
        builder.Property(x => x.Action).HasConversion<string>().HasMaxLength(40);
        builder.HasIndex(x => x.OccurredAt);
        builder.HasIndex(x => x.Action);
    }
}

public sealed class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
{
    public void Configure(EntityTypeBuilder<RefreshToken> builder)
    {
        builder.ToTable("refresh_tokens");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.TokenHash).HasMaxLength(128).IsRequired();
        builder.HasIndex(x => x.TokenHash).IsUnique();
        builder.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.Ignore(x => x.IsActive);
    }
}
