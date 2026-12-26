using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WorkflowSlaEngine.Application.Contracts;
using WorkflowSlaEngine.Application.Services;

namespace WorkflowSlaEngine.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/dashboard")]
public sealed class DashboardController : ControllerBase
{
    private readonly DashboardService _dashboard;

    public DashboardController(DashboardService dashboard)
    {
        _dashboard = dashboard;
    }

    [HttpGet("metrics")]
    public async Task<ActionResult<DashboardMetricsDto>> Metrics(CancellationToken cancellationToken) =>
        Ok(await _dashboard.GetAsync(cancellationToken));
}
