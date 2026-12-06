using LittleLeaf.Application.Abstractions.Persistence;
using LittleLeaf.Application.Common;
using LittleLeaf.Domain.Entities;
using LittleLeaf.Domain.Exceptions;

namespace LittleLeaf.Application.Payments;

public sealed record PaymentDto(
    Guid PaymentId,
    Guid RentalId,
    Guid UserId,
    string PaymentType,
    decimal Amount,
    string PaymentStatus,
    string? PaymentMethod,
    string? ProviderReference,
    DateTimeOffset? PaidAt,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

public interface IPaymentService
{
    Task<IReadOnlyList<PaymentDto>> GetMyPaymentsAsync(CancellationToken cancellationToken = default);
    Task<PaymentDto> GetByIdAsync(Guid paymentId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PaymentDto>> GetByRentalIdAsync(Guid rentalId, CancellationToken cancellationToken = default);
}

public sealed class PaymentService : IPaymentService
{
    private readonly IPaymentRepository _paymentRepository;
    private readonly IRentalRepository _rentalRepository;
    private readonly ICurrentUserService _currentUser;

    public PaymentService(
        IPaymentRepository paymentRepository,
        IRentalRepository rentalRepository,
        ICurrentUserService currentUser)
    {
        _paymentRepository = paymentRepository;
        _rentalRepository = rentalRepository;
        _currentUser = currentUser;
    }

    public async Task<IReadOnlyList<PaymentDto>> GetMyPaymentsAsync(CancellationToken cancellationToken = default)
    {
        var payments = await _paymentRepository.GetByUserIdAsync(_currentUser.GetRequiredUserId(), cancellationToken);
        return payments.Select(ToDto).ToList();
    }

    public async Task<PaymentDto> GetByIdAsync(Guid paymentId, CancellationToken cancellationToken = default)
    {
        var payment = await _paymentRepository.GetByIdAsync(paymentId, cancellationToken)
                      ?? throw new NotFoundException("Payment not found.");
        await EnsureCanViewAsync(payment, cancellationToken);
        return ToDto(payment);
    }

    public async Task<IReadOnlyList<PaymentDto>> GetByRentalIdAsync(Guid rentalId, CancellationToken cancellationToken = default)
    {
        var rental = await _rentalRepository.GetByIdAsync(rentalId, cancellationToken)
                     ?? throw new NotFoundException("Rental not found.");
        var userId = _currentUser.GetRequiredUserId();
        if (rental.RenterId != userId && rental.OwnerId != userId)
            throw new ForbiddenException("You cannot view payments for this rental.");

        var payments = await _paymentRepository.GetByRentalIdAsync(rentalId, cancellationToken);
        return payments.Select(ToDto).ToList();
    }

    private async Task EnsureCanViewAsync(Payment payment, CancellationToken cancellationToken)
    {
        var userId = _currentUser.GetRequiredUserId();
        if (payment.UserId == userId)
            return;

        var rental = await _rentalRepository.GetByIdAsync(payment.RentalId, cancellationToken);
        if (rental is null || (rental.OwnerId != userId && rental.RenterId != userId))
            throw new ForbiddenException("You cannot view this payment.");
    }

    private static PaymentDto ToDto(Payment payment) => new(
        payment.PaymentId,
        payment.RentalId,
        payment.UserId,
        payment.PaymentType,
        payment.Amount,
        payment.PaymentStatus,
        payment.PaymentMethod,
        payment.ProviderReference,
        payment.PaidAt,
        payment.CreatedAt,
        payment.UpdatedAt);
}
