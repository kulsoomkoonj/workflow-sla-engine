using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WorkflowSlaEngine.Application.Contracts;
using WorkflowSlaEngine.Application.Services;
using WorkflowSlaEngine.Domain.Enums;

namespace WorkflowSlaEngine.Api.Controllers;

[ApiController]
[Authorize(Policy = "ApproverOrAdmin")]
[Route("api/audit")]
public sealed class AuditController : ControllerBase
{
    private readonly AuditQueryService _audit;

    public AuditController(AuditQueryService audit)
    {
        _audit = audit;
    }

    [HttpGet]
    public async Task<ActionResult<PagedResult<AuditEventDto>>> List(
        [FromQuery] AuditAction? action,
        [FromQuery] string? search,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 25,
        CancellationToken cancellationToken = default) =>
        Ok(await _audit.ListAsync(action, search, page, pageSize, cancellationToken));
}
