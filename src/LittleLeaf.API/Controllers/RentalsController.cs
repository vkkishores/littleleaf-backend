using LittleLeaf.Application.Rentals;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LittleLeaf.API.Controllers;

[ApiController]
[Authorize]
[Route("api/rentals")]
public sealed class RentalsController : ControllerBase
{
    private readonly IRentalService _rentalService;

    public RentalsController(IRentalService rentalService)
    {
        _rentalService = rentalService;
    }

    [HttpPost]
    public async Task<ActionResult<RentalDto>> Create([FromBody] CreateRentalRequest request, CancellationToken cancellationToken)
        => Ok(await _rentalService.CreateAsync(request, cancellationToken));

    [HttpGet("{rentalId:guid}")]
    public async Task<ActionResult<RentalDto>> GetById(Guid rentalId, CancellationToken cancellationToken)
        => Ok(await _rentalService.GetByIdAsync(rentalId, cancellationToken));

    [HttpGet("my-rentals")]
    public async Task<ActionResult<IReadOnlyList<RentalDto>>> MyRentals([FromQuery] string? statusGroup, CancellationToken cancellationToken)
        => Ok(await _rentalService.GetMyRentalsAsync(statusGroup, cancellationToken));

    [HttpGet("owner-requests")]
    public async Task<ActionResult<IReadOnlyList<RentalDto>>> OwnerRequests([FromQuery] string? status, CancellationToken cancellationToken)
        => Ok(await _rentalService.GetOwnerRequestsAsync(status, cancellationToken));

    [HttpGet("history")]
    public async Task<ActionResult<IReadOnlyList<RentalDto>>> History(CancellationToken cancellationToken)
        => Ok(await _rentalService.GetHistoryAsync(cancellationToken));

    [HttpPost("{rentalId:guid}/approve")]
    public async Task<ActionResult<RentalDto>> Approve(Guid rentalId, [FromBody] RentalActionRequest? request, CancellationToken cancellationToken)
        => Ok(await _rentalService.ApproveAsync(rentalId, request, cancellationToken));

    [HttpPost("{rentalId:guid}/reject")]
    public async Task<ActionResult<RentalDto>> Reject(Guid rentalId, [FromBody] RentalActionRequest? request, CancellationToken cancellationToken)
        => Ok(await _rentalService.RejectAsync(rentalId, request, cancellationToken));

    [HttpPost("{rentalId:guid}/cancel")]
    public async Task<ActionResult<RentalDto>> Cancel(Guid rentalId, [FromBody] RentalActionRequest? request, CancellationToken cancellationToken)
        => Ok(await _rentalService.CancelAsync(rentalId, request, cancellationToken));

    [HttpPost("{rentalId:guid}/handover")]
    public async Task<ActionResult<RentalDto>> Handover(Guid rentalId, [FromBody] RentalActionRequest? request, CancellationToken cancellationToken)
        => Ok(await _rentalService.HandoverAsync(rentalId, request, cancellationToken));

    [HttpPost("{rentalId:guid}/return")]
    public async Task<ActionResult<RentalDto>> Return(Guid rentalId, [FromBody] RentalActionRequest? request, CancellationToken cancellationToken)
        => Ok(await _rentalService.ReturnAsync(rentalId, request, cancellationToken));
}
