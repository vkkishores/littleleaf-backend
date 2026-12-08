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
    public async Task<ActionResult<IReadOnlyList<CommunityDto>>> GetActive(CancellationToken cancellationToken)
        => Ok(await _communityService.GetActiveAsync(cancellationToken));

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
}
