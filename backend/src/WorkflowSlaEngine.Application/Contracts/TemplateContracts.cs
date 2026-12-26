namespace WorkflowSlaEngine.Application.Contracts;

public sealed record StageDefinitionDto(
    Guid Id,
    int SortOrder,
    string Name,
    string Instructions,
    string RequiredRole,
    int SlaHours);

public sealed record TemplateDto(
    Guid Id,
    string Name,
    string Description,
    string Category,
    bool IsActive,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    IReadOnlyList<StageDefinitionDto> Stages);

public sealed record UpsertStageRequest(
    string Name,
    string Instructions,
    string RequiredRole,
    int SlaHours);

public sealed record UpsertTemplateRequest(
    string Name,
    string Description,
    string Category,
    IReadOnlyList<UpsertStageRequest> Stages);
