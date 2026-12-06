using LittleLeaf.Application.Payments;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LittleLeaf.API.Controllers;

[ApiController]
[Authorize]
[Route("api/payments")]
public sealed class PaymentsController : ControllerBase
{
    private readonly IPaymentService _paymentService;

    public PaymentsController(IPaymentService paymentService)
    {
        _paymentService = paymentService;
    }

    [HttpGet("my-payments")]
    public async Task<ActionResult<IReadOnlyList<PaymentDto>>> MyPayments(CancellationToken cancellationToken)
        => Ok(await _paymentService.GetMyPaymentsAsync(cancellationToken));

    [HttpGet("{paymentId:guid}")]
    public async Task<ActionResult<PaymentDto>> GetById(Guid paymentId, CancellationToken cancellationToken)
        => Ok(await _paymentService.GetByIdAsync(paymentId, cancellationToken));

    [HttpGet("rentals/{rentalId:guid}")]
    public async Task<ActionResult<IReadOnlyList<PaymentDto>>> GetByRental(Guid rentalId, CancellationToken cancellationToken)
        => Ok(await _paymentService.GetByRentalIdAsync(rentalId, cancellationToken));
}
