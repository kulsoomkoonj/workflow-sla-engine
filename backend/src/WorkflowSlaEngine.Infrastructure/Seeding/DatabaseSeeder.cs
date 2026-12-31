using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using WorkflowSlaEngine.Domain.Constants;
using WorkflowSlaEngine.Domain.Entities;
using WorkflowSlaEngine.Domain.Enums;
using WorkflowSlaEngine.Infrastructure.Persistence;

namespace WorkflowSlaEngine.Infrastructure.Seeding;

public sealed class DatabaseSeeder
{
    public const string DemoPasswordAdmin = "Admin123!";
    public const string DemoPasswordApprover = "Approver123!";
    public const string DemoPasswordRequester = "Requester123!";

    private readonly AppDbContext _db;
    private readonly UserManager<ApplicationUser> _users;
    private readonly RoleManager<IdentityRole<Guid>> _roles;
    private readonly ILogger<DatabaseSeeder> _logger;

    public DatabaseSeeder(
        AppDbContext db,
        UserManager<ApplicationUser> users,
        RoleManager<IdentityRole<Guid>> roles,
        ILogger<DatabaseSeeder> logger)
    {
        _db = db;
        _users = users;
        _roles = roles;
        _logger = logger;
    }

    public Task EnsureRolesAsync() => SeedRolesAsync();

    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        await SeedRolesAsync();
        var admin = await EnsureUserAsync("admin", "Amina Rahman", "admin@workflow.local", DemoPasswordAdmin, [AppRoles.Admin, AppRoles.Approver, AppRoles.Requester]);
        var approver = await EnsureUserAsync("approver", "Jonas Hale", "approver@workflow.local", DemoPasswordApprover, [AppRoles.Approver]);
        var requester = await EnsureUserAsync("requester", "Priya Shah", "requester@workflow.local", DemoPasswordRequester, [AppRoles.Requester]);

        if (await _db.Templates.AnyAsync(cancellationToken))
        {
            _logger.LogInformation("Seed data already present; skipping templates and requests.");
            return;
        }

        var now = DateTimeOffset.UtcNow;
        var cloud = CreateTemplate(admin.Id, now, "Cloud Infrastructure Budget", "Finance",
            "Request additional cloud spend for production workloads, including forecast, cost center, and rollback plan.",
            [
                ("Engineering Review", "Validate capacity need, architecture impact, and monthly run-rate.", AppRoles.Approver, 24),
                ("Finance Approval", "Confirm budget availability and forecast variance.", AppRoles.Approver, 48),
                ("Executive Sign-off", "Authorize spend above the operating threshold.", AppRoles.Admin, 24)
            ]);

        var access = CreateTemplate(admin.Id, now, "Production Access", "Security",
            "Time-boxed production access for incident response, deployments, or break-glass support.",
            [
                ("Security Review", "Confirm least-privilege scope, duration, and ticket linkage.", AppRoles.Approver, 8),
                ("Platform Approval", "Grant access window and record compensating controls.", AppRoles.Admin, 12)
            ]);

        var vendor = CreateTemplate(admin.Id, now, "Vendor Onboarding", "Operations",
            "Onboard a new vendor after security, legal, and finance checks.",
            [
                ("Procurement Review", "Validate commercial terms and supplier profile.", AppRoles.Approver, 24),
                ("Legal Review", "Review contract, DPA, and liability clauses.", AppRoles.Approver, 48),
                ("Finance Approval", "Approve payment terms and vendor master data.", AppRoles.Admin, 24)
            ]);

        var contract = CreateTemplate(admin.Id, now, "Contract Sign-off", "Legal",
            "Route a customer or supplier contract through legal, finance, and executive authorization.",
            [
                ("Legal Review", "Confirm clause deviations and residual risk.", AppRoles.Approver, 24),
                ("Finance Review", "Confirm commercial exposure and revenue recognition.", AppRoles.Approver, 24),
                ("Admin Authorization", "Authorize signature and archive the executed copy.", AppRoles.Admin, 12)
            ]);

        _db.Templates.AddRange(cloud, access, vendor, contract);
        await _db.SaveChangesAsync(cancellationToken);

        var healthy = CreateSubmittedRequest(cloud, requester, now.AddHours(-6), "REQ-2026-0001",
            "Increase production Kubernetes node pool",
            "Add four memory-optimized nodes in eu-west-1 to absorb Q1 traffic.",
            "Current pool is at 82% sustained utilization during peak checkout.",
            RequestPriority.High, 18400, "CC-CLOUD-19");
        Activate(healthy, 1, now.AddHours(-6), now.AddHours(18));

        var approaching = CreateSubmittedRequest(access, requester, now.AddHours(-7), "REQ-2026-0002",
            "Break-glass access for payments API",
            "Need 4-hour production access to inspect failed settlement jobs.",
            "Incident INC-4412 is blocking merchant payouts.",
            RequestPriority.Critical, null, "CC-SEC-04");
        Activate(approaching, 1, now.AddHours(-7), now.AddMinutes(40));

        var breached = CreateSubmittedRequest(vendor, requester, now.AddHours(-30), "REQ-2026-0003",
            "Onboard Northwind Logistics",
            "New last-mile carrier for EU returns.",
            "Current carrier SLA misses are affecting refund cycle time.",
            RequestPriority.Normal, 0, "CC-OPS-11");
        Activate(breached, 1, now.AddHours(-30), now.AddHours(-6));

        var approved = CreateSubmittedRequest(contract, requester, now.AddDays(-4), "REQ-2026-0004",
            "Renew analytics platform MSA",
            "Three-year renewal with a 6% volume discount.",
            "Avoid a 14-day lapse in the current master agreement.",
            RequestPriority.High, 126000, "CC-LEG-02");
        CompleteApproved(approved, approver, admin, now.AddDays(-3));

        var rejected = CreateSubmittedRequest(cloud, requester, now.AddDays(-2), "REQ-2026-0005",
            "Prototype GPU cluster for internal demo",
            "Stand up an 8-GPU cluster for a two-week internal showcase.",
            "The demo can run on reserved staging capacity instead.",
            RequestPriority.Low, 9200, "CC-CLOUD-19");
        RejectFirstStage(rejected, approver, now.AddDays(-2).AddHours(5),
            "Staging capacity already covers the showcase window. Resubmit only if production traffic requires it.");

        var returned = CreateSubmittedRequest(access, requester, now.AddHours(-10), "REQ-2026-0006",
            "Read-only warehouse access for finance close",
            "Need SELECT on ledger tables during month-end close.",
            "Close checklist requires reconciling payout exceptions.",
            RequestPriority.Normal, null, "CC-FIN-08");
        ReturnFirstStage(returned, approver, now.AddHours(-8),
            "Please attach the close ticket ID and reduce the window from 14 days to 72 hours.");

        var draft = CreateDraftRequest(vendor, requester, now.AddHours(-1), "REQ-2026-0007",
            "Onboard Helios Observability",
            "Evaluate a replacement APM vendor.",
            "Current APM contract expires next quarter.",
            RequestPriority.Normal, 24000, "CC-OPS-11");

        _db.Requests.AddRange(healthy, approaching, breached, approved, rejected, returned, draft);
        await _db.SaveChangesAsync(cancellationToken);

        _db.AuditEvents.AddRange(
            Audit(now.AddDays(-20), admin, AuditAction.TemplateCreated, nameof(WorkflowTemplate), cloud.Id, "Created workflow template 'Cloud Infrastructure Budget'."),
            Audit(now.AddDays(-4), requester, AuditAction.RequestSubmitted, nameof(WorkflowRequest), approved.Id, "Submitted request REQ-2026-0004."),
            Audit(now.AddDays(-3), admin, AuditAction.StageApproved, nameof(WorkflowRequest), approved.Id, "Amina Rahman approved stage 'Admin Authorization' on REQ-2026-0004."),
            Audit(now.AddDays(-2), requester, AuditAction.RequestSubmitted, nameof(WorkflowRequest), rejected.Id, "Submitted request REQ-2026-0005."),
            Audit(now.AddDays(-2).AddHours(5), approver, AuditAction.StageRejected, nameof(WorkflowRequest), rejected.Id, "Jonas Hale rejected REQ-2026-0005."),
            Audit(now.AddHours(-7), requester, AuditAction.RequestSubmitted, nameof(WorkflowRequest), approaching.Id, "Submitted request REQ-2026-0002."),
            Audit(now.AddHours(-30), requester, AuditAction.RequestSubmitted, nameof(WorkflowRequest), breached.Id, "Submitted request REQ-2026-0003."));
        await _db.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Seeded demo users, workflow templates, and sample requests.");
    }

    private async Task SeedRolesAsync()
    {
        foreach (var role in AppRoles.All)
        {
            if (!await _roles.RoleExistsAsync(role))
            {
                await _roles.CreateAsync(new IdentityRole<Guid>(role) { Id = Guid.NewGuid() });
            }
        }
    }

    private async Task<ApplicationUser> EnsureUserAsync(
        string userName,
        string displayName,
        string email,
        string password,
        string[] roles)
    {
        var user = await _users.FindByNameAsync(userName);
        if (user is null)
        {
            user = new ApplicationUser
            {
                Id = Guid.NewGuid(),
                UserName = userName,
                Email = email,
                EmailConfirmed = true,
                DisplayName = displayName,
                CreatedAt = DateTimeOffset.UtcNow,
                IsActive = true
            };

            var created = await _users.CreateAsync(user, password);
            if (!created.Succeeded)
            {
                throw new InvalidOperationException(string.Join("; ", created.Errors.Select(e => e.Description)));
            }
        }

        foreach (var role in roles)
        {
            if (!await _users.IsInRoleAsync(user, role))
            {
                await _users.AddToRoleAsync(user, role);
            }
        }

        return user;
    }

    private static WorkflowTemplate CreateTemplate(
        Guid adminId,
        DateTimeOffset now,
        string name,
        string category,
        string description,
        (string Name, string Instructions, string Role, int SlaHours)[] stages)
    {
        var template = new WorkflowTemplate
        {
            Id = Guid.NewGuid(),
            Name = name,
            Description = description,
            Category = category,
            IsActive = true,
            CreatedAt = now.AddDays(-20),
            UpdatedAt = now.AddDays(-2),
            CreatedByUserId = adminId
        };

        var order = 1;
        foreach (var stage in stages)
        {
            template.Stages.Add(new WorkflowStageDefinition
            {
                Id = Guid.NewGuid(),
                TemplateId = template.Id,
                SortOrder = order++,
                Name = stage.Name,
                Instructions = stage.Instructions,
                RequiredRole = stage.Role,
                SlaHours = stage.SlaHours
            });
        }

        return template;
    }

    private static WorkflowRequest CreateDraftRequest(
        WorkflowTemplate template,
        ApplicationUser requester,
        DateTimeOffset created,
        string number,
        string title,
        string description,
        string justification,
        RequestPriority priority,
        decimal? amount,
        string? costCenter)
    {
        var request = new WorkflowRequest
        {
            Id = Guid.NewGuid(),
            RequestNumber = number,
            TemplateId = template.Id,
            RequesterId = requester.Id,
            Title = title,
            Description = description,
            BusinessJustification = justification,
            Priority = priority,
            Amount = amount,
            CostCenter = costCenter,
            Status = RequestStatus.Draft,
            CreatedAt = created,
            UpdatedAt = created,
            ConcurrencyStamp = Guid.NewGuid()
        };

        foreach (var definition in template.Stages.OrderBy(s => s.SortOrder))
        {
            request.Stages.Add(new RequestStage
            {
                Id = Guid.NewGuid(),
                RequestId = request.Id,
                StageDefinitionId = definition.Id,
                SortOrder = definition.SortOrder,
                Name = definition.Name,
                Instructions = definition.Instructions,
                RequiredRole = definition.RequiredRole,
                SlaHours = definition.SlaHours,
                Status = StageStatus.Pending,
                ConcurrencyStamp = Guid.NewGuid()
            });
        }

        return request;
    }

    private static WorkflowRequest CreateSubmittedRequest(
        WorkflowTemplate template,
        ApplicationUser requester,
        DateTimeOffset submitted,
        string number,
        string title,
        string description,
        string justification,
        RequestPriority priority,
        decimal? amount,
        string? costCenter)
    {
        var request = CreateDraftRequest(template, requester, submitted.AddHours(-1), number, title, description, justification, priority, amount, costCenter);
        request.Status = RequestStatus.InProgress;
        request.SubmittedAt = submitted;
        request.UpdatedAt = submitted;
        return request;
    }

    private static void Activate(WorkflowRequest request, int stageOrder, DateTimeOffset started, DateTimeOffset due)
    {
        var stage = request.Stages.Single(s => s.SortOrder == stageOrder);
        stage.Status = StageStatus.Active;
        stage.StartedAt = started;
        stage.DueAt = due;
        request.CurrentStageOrder = stageOrder;
        request.UpdatedAt = started;
    }

    private static void CompleteApproved(WorkflowRequest request, ApplicationUser approver, ApplicationUser admin, DateTimeOffset completed)
    {
        var cursor = request.SubmittedAt ?? completed.AddDays(-1);
        foreach (var stage in request.Stages.OrderBy(s => s.SortOrder))
        {
            var actor = stage.RequiredRole == AppRoles.Admin ? admin : approver;
            stage.Status = StageStatus.Approved;
            stage.StartedAt = cursor;
            stage.DueAt = cursor.AddHours(stage.SlaHours);
            stage.CompletedAt = cursor.AddHours(3);
            stage.Decision = StageDecision.Approve;
            stage.DecisionByUserId = actor.Id;
            stage.DecisionByDisplayName = actor.DisplayName;
            stage.DecisionRationale = "Approved against policy and supporting evidence.";
            cursor = stage.CompletedAt.Value;
        }

        request.Status = RequestStatus.Approved;
        request.CurrentStageOrder = request.Stages.Max(s => s.SortOrder);
        request.CompletedAt = completed;
        request.UpdatedAt = completed;
    }

    private static void RejectFirstStage(WorkflowRequest request, ApplicationUser approver, DateTimeOffset at, string rationale)
    {
        var first = request.Stages.OrderBy(s => s.SortOrder).First();
        first.Status = StageStatus.Rejected;
        first.StartedAt = request.SubmittedAt;
        first.DueAt = request.SubmittedAt?.AddHours(first.SlaHours);
        first.CompletedAt = at;
        first.Decision = StageDecision.Reject;
        first.DecisionByUserId = approver.Id;
        first.DecisionByDisplayName = approver.DisplayName;
        first.DecisionRationale = rationale;

        foreach (var pending in request.Stages.Where(s => s.SortOrder > 1))
        {
            pending.Status = StageStatus.Skipped;
            pending.CompletedAt = at;
        }

        request.Status = RequestStatus.Rejected;
        request.CurrentStageOrder = 1;
        request.CompletedAt = at;
        request.UpdatedAt = at;
    }

    private static void ReturnFirstStage(WorkflowRequest request, ApplicationUser approver, DateTimeOffset at, string rationale)
    {
        var first = request.Stages.OrderBy(s => s.SortOrder).First();
        first.Status = StageStatus.ChangesRequested;
        first.StartedAt = request.SubmittedAt;
        first.DueAt = request.SubmittedAt?.AddHours(first.SlaHours);
        first.CompletedAt = at;
        first.Decision = StageDecision.RequestChanges;
        first.DecisionByUserId = approver.Id;
        first.DecisionByDisplayName = approver.DisplayName;
        first.DecisionRationale = rationale;
        request.Status = RequestStatus.ChangesRequested;
        request.CurrentStageOrder = 1;
        request.UpdatedAt = at;
    }

    private static AuditEvent Audit(
        DateTimeOffset at,
        ApplicationUser actor,
        AuditAction action,
        string entityType,
        Guid entityId,
        string summary) =>
        new()
        {
            Id = Guid.NewGuid(),
            OccurredAt = at,
            ActorUserId = actor.Id,
            ActorDisplayName = actor.DisplayName,
            Action = action,
            EntityType = entityType,
            EntityId = entityId,
            Summary = summary,
            DetailsJson = "{}"
        };
}
