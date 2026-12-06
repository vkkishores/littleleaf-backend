using LittleLeaf.Domain.Entities;

namespace LittleLeaf.Application.Abstractions.Persistence;

public interface IPaymentRepository
{
    Task<Payment?> GetByIdAsync(Guid paymentId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Payment>> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Payment>> GetByRentalIdAsync(Guid rentalId, CancellationToken cancellationToken = default);
    Task<Payment> InsertAsync(Payment payment, CancellationToken cancellationToken = default);
    Task UpdateStatusAsync(Guid paymentId, string status, CancellationToken cancellationToken = default);
    Task MarkDepositRefundPendingAsync(Guid rentalId, CancellationToken cancellationToken = default);
}
