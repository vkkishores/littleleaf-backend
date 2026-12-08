using LittleLeaf.Application.Listings;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LittleLeaf.API.Controllers;

[ApiController]
[Authorize]
[Route("api/listings")]
public sealed class ListingsController : ControllerBase
{
    private readonly IListingService _listingService;

    public ListingsController(IListingService listingService)
    {
        _listingService = listingService;
    }

    [HttpPost]
    public async Task<ActionResult<ListingDto>> Create([FromBody] CreateListingRequest request, CancellationToken cancellationToken)
        => Ok(await _listingService.CreateAsync(request, cancellationToken));

    [HttpGet("my-listings")]
    public async Task<ActionResult<IReadOnlyList<ListingDto>>> GetMine(
        [FromQuery] string? status,
        [FromQuery] string? search,
        CancellationToken cancellationToken)
        => Ok(await _listingService.GetMyListingsAsync(status, search, cancellationToken));

    [HttpGet("my-listings/summary")]
    public async Task<ActionResult<OwnerListingSummaryDto>> GetSummary(CancellationToken cancellationToken)
        => Ok(await _listingService.GetMySummaryAsync(cancellationToken));

    [AllowAnonymous]
    [HttpGet("{listingId:guid}")]
    public async Task<ActionResult<ListingDto>> GetById(Guid listingId, CancellationToken cancellationToken)
        => Ok(await _listingService.GetByIdAsync(listingId, cancellationToken));

    [HttpPut("{listingId:guid}")]
    public async Task<ActionResult<ListingDto>> Update(Guid listingId, [FromBody] UpdateListingRequest request, CancellationToken cancellationToken)
        => Ok(await _listingService.UpdateAsync(listingId, request, cancellationToken));

    [HttpPatch("{listingId:guid}/status")]
    public async Task<ActionResult<ListingDto>> UpdateStatus(Guid listingId, [FromBody] UpdateListingStatusRequest request, CancellationToken cancellationToken)
        => Ok(await _listingService.UpdateStatusAsync(listingId, request, cancellationToken));

    [HttpDelete("{listingId:guid}")]
    public async Task<IActionResult> Delete(Guid listingId, CancellationToken cancellationToken)
    {
        await _listingService.DeleteAsync(listingId, cancellationToken);
        return NoContent();
    }

    [HttpPost("{listingId:guid}/images")]
    [RequestSizeLimit(10_000_000)]
    public async Task<ActionResult<ListingImageDto>> UploadImage(
        Guid listingId,
        IFormFile file,
        [FromQuery] bool isCover = false,
        CancellationToken cancellationToken = default)
    {
        await using var stream = file.OpenReadStream();
        var image = await _listingService.AddImageAsync(listingId, stream, file.FileName, file.ContentType, isCover, cancellationToken);
        return Ok(image);
    }

    [HttpDelete("{listingId:guid}/images/{imageId:guid}")]
    public async Task<IActionResult> DeleteImage(Guid listingId, Guid imageId, CancellationToken cancellationToken)
    {
        await _listingService.RemoveImageAsync(listingId, imageId, cancellationToken);
        return NoContent();
    }

    [HttpPatch("{listingId:guid}/images/{imageId:guid}/cover")]
    public async Task<ActionResult<IReadOnlyList<ListingImageDto>>> SetCoverImage(
        Guid listingId,
        Guid imageId,
        CancellationToken cancellationToken)
        => Ok(await _listingService.SetCoverImageAsync(listingId, imageId, cancellationToken));
}
