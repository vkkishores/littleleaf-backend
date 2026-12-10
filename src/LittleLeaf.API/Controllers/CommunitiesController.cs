using LittleLeaf.Application.Communities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LittleLeaf.API.Controllers;

[ApiController]
[Route("api/communities")]
public sealed class CommunitiesController : ControllerBase
{
    private readonly ICommunityService _communityService;

    public CommunitiesController(ICommunityService communityService)
    {
        _communityService = communityService;
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<IReadOnlyList<CommunityDto>>> GetActive(
        [FromQuery] string? search,
        CancellationToken cancellationToken)
        => Ok(await _communityService.GetActiveAsync(search, cancellationToken));

    [HttpGet("check-name")]
    [AllowAnonymous]
    public async Task<ActionResult<CommunityNameCheckDto>> CheckName(
        [FromQuery] string name,
        CancellationToken cancellationToken)
        => Ok(await _communityService.CheckNameAsync(name, cancellationToken));

    [HttpGet("{communityId:guid}")]
    [AllowAnonymous]
    public async Task<ActionResult<CommunityDto>> GetById(Guid communityId, CancellationToken cancellationToken)
        => Ok(await _communityService.GetByIdAsync(communityId, cancellationToken));

    [HttpPost]
    [Authorize(Roles = "ADMIN")]
    public async Task<ActionResult<CommunityDto>> Create(
        [FromBody] CreateCommunityRequest request,
        CancellationToken cancellationToken)
    {
        var created = await _communityService.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { communityId = created.CommunityId }, created);
    }

    [HttpPost("requests")]
    [Authorize]
    public async Task<ActionResult<CommunityRequestDto>> RequestCommunity(
        [FromBody] CreateCommunityRequest request,
        CancellationToken cancellationToken)
    {
        var created = await _communityService.RequestCommunityAsync(request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, created);
    }

    [HttpGet("requests")]
    [Authorize(Roles = "ADMIN")]
    public async Task<ActionResult<IReadOnlyList<CommunityRequestDto>>> GetRequests(
        [FromQuery] string? status,
        CancellationToken cancellationToken)
        => Ok(await _communityService.GetRequestsAsync(status, cancellationToken));

    [HttpPost("requests/{requestId:guid}/approve")]
    [Authorize(Roles = "ADMIN")]
    public async Task<ActionResult<CommunityDto>> ApproveRequest(
        Guid requestId,
        CancellationToken cancellationToken)
        => Ok(await _communityService.ApproveRequestAsync(requestId, cancellationToken));

    [HttpPost("requests/{requestId:guid}/reject")]
    [Authorize(Roles = "ADMIN")]
    public async Task<ActionResult<CommunityRequestDto>> RejectRequest(
        Guid requestId,
        CancellationToken cancellationToken)
        => Ok(await _communityService.RejectRequestAsync(requestId, cancellationToken));
}
