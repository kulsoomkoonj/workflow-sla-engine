using Microsoft.EntityFrameworkCore;
using WorkflowSlaEngine.Domain.Entities;

namespace WorkflowSlaEngine.Application.Abstractions;

public interface IAppDbContext
{
    DbSet<ApplicationUser> Users { get; }
    DbSet<WorkflowTemplate> Templates { get; }
    DbSet<WorkflowStageDefinition> StageDefinitions { get; }
    DbSet<WorkflowRequest> Requests { get; }
    DbSet<RequestStage> RequestStages { get; }
    DbSet<AuditEvent> AuditEvents { get; }
    DbSet<RefreshToken> RefreshTokens { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
