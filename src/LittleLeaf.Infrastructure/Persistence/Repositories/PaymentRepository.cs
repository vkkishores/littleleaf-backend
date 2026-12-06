using Dapper;
using LittleLeaf.Application.Abstractions.Persistence;
using LittleLeaf.Application.Common;
using LittleLeaf.Domain.Entities;

namespace LittleLeaf.Infrastructure.Persistence.Repositories;

public sealed class PaymentRepository : RepositoryBase, IPaymentRepository
{
    public PaymentRepository(IUnitOfWork unitOfWork) : base(unitOfWork) { }

    private const string SelectSql = """
        SELECT payment_id AS PaymentId, rental_id AS RentalId, user_id AS UserId, payment_type AS PaymentType,
               amount AS Amount, payment_status AS PaymentStatus, payment_method AS PaymentMethod,
               provider_reference AS ProviderReference, paid_at AS PaidAt, created_at AS CreatedAt, updated_at AS UpdatedAt
        FROM payments
        """;

    public async Task<Payment?> GetByIdAsync(Guid paymentId, CancellationToken cancellationToken = default)
    {
        var (conn, tx) = await GetConnectionAsync(cancellationToken);
        return await conn.QuerySingleOrDefaultAsync<Payment>(new CommandDefinition(
            SelectSql + " WHERE payment_id = @paymentId", new { paymentId }, tx, cancellationToken: cancellationToken));
    }

    public async Task<IReadOnlyList<Payment>> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var (conn, tx) = await GetConnectionAsync(cancellationToken);
        var items = await conn.QueryAsync<Payment>(new CommandDefinition(
            SelectSql + " WHERE user_id = @userId ORDER BY created_at DESC",
            new { userId }, tx, cancellationToken: cancellationToken));
        return items.ToList();
    }

    public async Task<IReadOnlyList<Payment>> GetByRentalIdAsync(Guid rentalId, CancellationToken cancellationToken = default)
    {
        var (conn, tx) = await GetConnectionAsync(cancellationToken);
        var items = await conn.QueryAsync<Payment>(new CommandDefinition(
            SelectSql + " WHERE rental_id = @rentalId ORDER BY created_at",
            new { rentalId }, tx, cancellationToken: cancellationToken));
        return items.ToList();
    }

    public async Task<Payment> InsertAsync(Payment payment, CancellationToken cancellationToken = default)
    {
        var (conn, tx) = await GetConnectionAsync(cancellationToken);
        const string sql = """
            INSERT INTO payments (payment_id, rental_id, user_id, payment_type, amount, payment_status, payment_method, provider_reference, paid_at, created_at, updated_at)
            VALUES (@PaymentId, @RentalId, @UserId, @PaymentType, @Amount, @PaymentStatus, @PaymentMethod, @ProviderReference, @PaidAt, @CreatedAt, @UpdatedAt)
            """;
        await conn.ExecuteAsync(new CommandDefinition(sql, payment, tx, cancellationToken: cancellationToken));
        return payment;
    }

    public async Task UpdateStatusAsync(Guid paymentId, string status, CancellationToken cancellationToken = default)
    {
        var (conn, tx) = await GetConnectionAsync(cancellationToken);
        const string sql = """
            UPDATE payments SET payment_status = @status, updated_at = NOW()
            WHERE payment_id = @paymentId
            """;
        await conn.ExecuteAsync(new CommandDefinition(sql, new { paymentId, status }, tx, cancellationToken: cancellationToken));
    }

    public async Task MarkDepositRefundPendingAsync(Guid rentalId, CancellationToken cancellationToken = default)
    {
        var (conn, tx) = await GetConnectionAsync(cancellationToken);
        const string sql = """
            UPDATE payments
            SET payment_status = 'REFUND_PENDING', updated_at = NOW()
            WHERE rental_id = @rentalId
              AND payment_type = 'DEPOSIT'
              AND payment_status IN ('PENDING', 'PAID')
            """;
        await conn.ExecuteAsync(new CommandDefinition(sql, new { rentalId }, tx, cancellationToken: cancellationToken));
    }
}
