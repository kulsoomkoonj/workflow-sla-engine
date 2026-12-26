using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WorkflowSlaEngine.Application.Contracts;
using WorkflowSlaEngine.Application.Services;

namespace WorkflowSlaEngine.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/templates")]
public sealed class TemplatesController : ControllerBase
{
    private readonly TemplateService _templates;

    public TemplatesController(TemplateService templates)
    {
        _templates = templates;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<TemplateDto>>> List([FromQuery] bool includeInactive, CancellationToken cancellationToken) =>
        Ok(await _templates.ListAsync(includeInactive, cancellationToken));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<TemplateDto>> Get(Guid id, CancellationToken cancellationToken) =>
        Ok(await _templates.GetAsync(id, cancellationToken));

    [HttpPost]
    [Authorize(Policy = "AdminOnly")]
    public async Task<ActionResult<TemplateDto>> Create([FromBody] UpsertTemplateRequest request, CancellationToken cancellationToken)
    {
        var created = await _templates.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<ActionResult<TemplateDto>> Update(Guid id, [FromBody] UpsertTemplateRequest request, CancellationToken cancellationToken) =>
        Ok(await _templates.UpdateAsync(id, request, cancellationToken));

    [HttpDelete("{id:guid}")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> Deactivate(Guid id, CancellationToken cancellationToken)
    {
        await _templates.DeactivateAsync(id, cancellationToken);
        return NoContent();
    }
}
