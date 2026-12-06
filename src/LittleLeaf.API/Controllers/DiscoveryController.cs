using LittleLeaf.Application.Abstractions.Persistence;
using LittleLeaf.Application.Common;
using LittleLeaf.Application.Discovery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LittleLeaf.API.Controllers;

[ApiController]
[AllowAnonymous]
[Route("api/discovery")]
public sealed class DiscoveryController : ControllerBase
{
    private readonly IDiscoveryService _discoveryService;

    public DiscoveryController(IDiscoveryService discoveryService)
    {
        _discoveryService = discoveryService;
    }

    [HttpGet("books")]
    public Task<ActionResult<PagedResult<DiscoveryListingDto>>> Books(
        [FromQuery] string? search,
        [FromQuery] string? genre,
        [FromQuery] string? condition,
        [FromQuery] string? rentalFrequency,
        [FromQuery] decimal? minRentalAmount,
        [FromQuery] decimal? maxRentalAmount,
        [FromQuery] decimal? minDepositAmount,
        [FromQuery] decimal? maxDepositAmount,
        [FromQuery] string sortBy = "recent",
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
        => SearchInternal(search, genre, condition, rentalFrequency, minRentalAmount, maxRentalAmount,
            minDepositAmount, maxDepositAmount, null, null, null, sortBy, page, pageSize, cancellationToken);

    [HttpGet("search")]
    public Task<ActionResult<PagedResult<DiscoveryListingDto>>> Search(
        [FromQuery] string? q,
        [FromQuery] string? genre,
        [FromQuery] string? condition,
        [FromQuery] string? rentalFrequency,
        [FromQuery] decimal? minRentalAmount,
        [FromQuery] decimal? maxRentalAmount,
        [FromQuery] decimal? minDepositAmount,
        [FromQuery] decimal? maxDepositAmount,
        [FromQuery] string sortBy = "recent",
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
        => SearchInternal(q, genre, condition, rentalFrequency, minRentalAmount, maxRentalAmount,
            minDepositAmount, maxDepositAmount, null, null, null, sortBy, page, pageSize, cancellationToken);

    [HttpGet("nearby")]
    public Task<ActionResult<PagedResult<DiscoveryListingDto>>> Nearby(
        [FromQuery] decimal? latitude = null,
        [FromQuery] decimal? longitude = null,
        [FromQuery] double radiusKm = 5,
        [FromQuery] string? search = null,
        [FromQuery] string? genre = null,
        [FromQuery] string sortBy = "distance",
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
        => SearchInternal(search, genre, null, null, null, null, null, null, latitude, longitude, radiusKm, sortBy, page, pageSize, cancellationToken);

    [HttpGet("books/{listingId:guid}")]
    public async Task<ActionResult<DiscoveryListingDto>> GetByListingId(Guid listingId, CancellationToken cancellationToken)
        => Ok(await _discoveryService.GetByListingIdAsync(listingId, cancellationToken));

    private async Task<ActionResult<PagedResult<DiscoveryListingDto>>> SearchInternal(
        string? search,
        string? genre,
        string? condition,
        string? rentalFrequency,
        decimal? minRentalAmount,
        decimal? maxRentalAmount,
        decimal? minDepositAmount,
        decimal? maxDepositAmount,
        decimal? latitude,
        decimal? longitude,
        double? radiusKm,
        string sortBy,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var result = await _discoveryService.SearchAsync(new DiscoveryQuery
        {
            Search = search,
            Genre = genre,
            Condition = condition,
            RentalFrequency = rentalFrequency,
            MinRentalAmount = minRentalAmount,
            MaxRentalAmount = maxRentalAmount,
            MinDepositAmount = minDepositAmount,
            MaxDepositAmount = maxDepositAmount,
            Latitude = latitude,
            Longitude = longitude,
            RadiusKm = radiusKm,
            SortBy = sortBy,
            Page = page,
            PageSize = pageSize,
            AvailableOnly = true
        }, cancellationToken);

        return Ok(result);
    }
}
