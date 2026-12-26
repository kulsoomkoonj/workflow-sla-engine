using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WorkflowSlaEngine.Application.Contracts;
using WorkflowSlaEngine.Application.Services;
using WorkflowSlaEngine.Domain.Enums;

namespace WorkflowSlaEngine.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/requests")]
public sealed class RequestsController : ControllerBase
{
    private readonly RequestService _requests;

    public RequestsController(RequestService requests)
    {
        _requests = requests;
    }

    [HttpGet]
    public async Task<ActionResult<PagedResult<RequestListItemDto>>> List(
        [FromQuery] RequestStatus? status,
        [FromQuery] string? search,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default) =>
        Ok(await _requests.ListAsync(status, search, page, pageSize, cancellationToken));

    [HttpGet("inbox")]
    [Authorize(Policy = "ApproverOrAdmin")]
    public async Task<ActionResult<IReadOnlyList<InboxItemDto>>> Inbox(CancellationToken cancellationToken) =>
        Ok(await _requests.InboxAsync(cancellationToken));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<RequestDetailDto>> Get(Guid id, CancellationToken cancellationToken) =>
        Ok(await _requests.GetAsync(id, cancellationToken));

    [HttpPost]
    [Authorize(Policy = "RequesterOrAdmin")]
    public async Task<ActionResult<RequestDetailDto>> Create([FromBody] CreateRequestDto request, CancellationToken cancellationToken)
    {
        var created = await _requests.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<RequestDetailDto>> Update(Guid id, [FromBody] UpdateDraftRequestDto request, CancellationToken cancellationToken) =>
        Ok(await _requests.UpdateDraftAsync(id, request, cancellationToken));

    [HttpPost("{id:guid}/submit")]
    public async Task<ActionResult<RequestDetailDto>> Submit(Guid id, CancellationToken cancellationToken) =>
        Ok(await _requests.SubmitAsync(id, cancellationToken));

    [HttpPost("{id:guid}/resubmit")]
    public async Task<ActionResult<RequestDetailDto>> Resubmit(Guid id, CancellationToken cancellationToken) =>
        Ok(await _requests.ResubmitAsync(id, cancellationToken));

    [HttpPost("{id:guid}/cancel")]
    public async Task<ActionResult<RequestDetailDto>> Cancel(Guid id, CancellationToken cancellationToken) =>
        Ok(await _requests.CancelAsync(id, cancellationToken));

    [HttpPost("{id:guid}/stages/{stageId:guid}/approve")]
    [Authorize(Policy = "ApproverOrAdmin")]
    public async Task<ActionResult<RequestDetailDto>> Approve(Guid id, Guid stageId, [FromBody] StageActionRequest action, CancellationToken cancellationToken) =>
        Ok(await _requests.ApproveAsync(id, stageId, action, cancellationToken));

    [HttpPost("{id:guid}/stages/{stageId:guid}/request-changes")]
    [Authorize(Policy = "ApproverOrAdmin")]
    public async Task<ActionResult<RequestDetailDto>> RequestChanges(Guid id, Guid stageId, [FromBody] StageActionRequest action, CancellationToken cancellationToken) =>
        Ok(await _requests.RequestChangesAsync(id, stageId, action, cancellationToken));

    [HttpPost("{id:guid}/stages/{stageId:guid}/reject")]
    [Authorize(Policy = "ApproverOrAdmin")]
    public async Task<ActionResult<RequestDetailDto>> Reject(Guid id, Guid stageId, [FromBody] StageActionRequest action, CancellationToken cancellationToken) =>
        Ok(await _requests.RejectAsync(id, stageId, action, cancellationToken));
}
