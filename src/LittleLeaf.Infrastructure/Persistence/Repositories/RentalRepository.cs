using Dapper;
using LittleLeaf.Application.Abstractions.Persistence;
using LittleLeaf.Application.Common;
using LittleLeaf.Domain.Entities;

namespace LittleLeaf.Infrastructure.Persistence.Repositories;

public sealed class RentalRepository : RepositoryBase, IRentalRepository
{
    public RentalRepository(IUnitOfWork unitOfWork) : base(unitOfWork) { }

    private const string SelectSql = """
        SELECT rental_id AS RentalId, listing_id AS ListingId, renter_id AS RenterId, owner_id AS OwnerId,
               quantity AS Quantity, rental_frequency AS RentalFrequency, rental_period_count AS RentalPeriodCount,
               rental_start_date AS RentalStartDate, expected_return_date AS ExpectedReturnDate,
               actual_handover_date AS ActualHandoverDate, actual_return_date AS ActualReturnDate,
               rental_amount_per_period AS RentalAmountPerPeriod, deposit_per_copy AS DepositPerCopy,
               rental_total AS RentalTotal, deposit_total AS DepositTotal, total_payable AS TotalPayable,
               status AS Status, requested_at AS RequestedAt, approved_at AS ApprovedAt, rejected_at AS RejectedAt,
               cancelled_at AS CancelledAt, created_at AS CreatedAt, updated_at AS UpdatedAt
        FROM rentals
        """;

    private const string DetailSelectSql = """
        SELECT r.rental_id AS RentalId, r.listing_id AS ListingId, b.book_id AS BookId, b.title AS BookTitle,
               b.cover_image_url AS BookCoverImageUrl, r.renter_id AS RenterId, ru.first_name AS RenterFirstName,
               ru.last_name AS RenterLastName, r.owner_id AS OwnerId, ou.first_name AS OwnerFirstName,
               ou.last_name AS OwnerLastName, r.quantity AS Quantity, r.rental_frequency AS RentalFrequency,
               r.rental_period_count AS RentalPeriodCount, r.rental_start_date AS RentalStartDate,
               r.expected_return_date AS ExpectedReturnDate, r.actual_handover_date AS ActualHandoverDate,
               r.actual_return_date AS ActualReturnDate, r.rental_amount_per_period AS RentalAmountPerPeriod,
               r.deposit_per_copy AS DepositPerCopy, r.rental_total AS RentalTotal, r.deposit_total AS DepositTotal,
               r.total_payable AS TotalPayable, r.status AS Status, r.requested_at AS RequestedAt
        FROM rentals r
        INNER JOIN book_listings bl ON bl.listing_id = r.listing_id
        INNER JOIN books b ON b.book_id = bl.book_id
        INNER JOIN users ru ON ru.user_id = r.renter_id
        INNER JOIN users ou ON ou.user_id = r.owner_id
        """;

    public async Task<Rental?> GetByIdAsync(Guid rentalId, CancellationToken cancellationToken = default)
    {
        var (conn, tx) = await GetConnectionAsync(cancellationToken);
        return await conn.QuerySingleOrDefaultAsync<Rental>(new CommandDefinition(
            SelectSql + " WHERE rental_id = @rentalId", new { rentalId }, tx, cancellationToken: cancellationToken));
    }

    public async Task<RentalDetailRow?> GetDetailByIdAsync(Guid rentalId, CancellationToken cancellationToken = default)
    {
        var (conn, tx) = await GetConnectionAsync(cancellationToken);
        return await conn.QuerySingleOrDefaultAsync<RentalDetailRow>(new CommandDefinition(
            DetailSelectSql + " WHERE r.rental_id = @rentalId", new { rentalId }, tx, cancellationToken: cancellationToken));
    }

    public async Task<IReadOnlyList<RentalDetailRow>> GetByRenterAsync(Guid renterId, string? statusGroup, CancellationToken cancellationToken = default)
    {
        var (conn, tx) = await GetConnectionAsync(cancellationToken);
        var sql = DetailSelectSql + " WHERE r.renter_id = @renterId";
        object parameters;

        if (string.Equals(statusGroup, "current", StringComparison.OrdinalIgnoreCase))
        {
            sql += " AND r.status = ANY(@statuses)";
            parameters = new { renterId, statuses = new[] { "REQUESTED", "APPROVED", "ACTIVE", "OVERDUE" } };
        }
        else if (!string.IsNullOrWhiteSpace(statusGroup))
        {
            sql += " AND r.status = @status";
            parameters = new { renterId, status = statusGroup.ToUpperInvariant() };
        }
        else
        {
            parameters = new { renterId };
        }

        sql += " ORDER BY r.requested_at DESC";
        var items = await conn.QueryAsync<RentalDetailRow>(new CommandDefinition(sql, parameters, tx, cancellationToken: cancellationToken));
        return items.ToList();
    }

    public async Task<IReadOnlyList<RentalDetailRow>> GetByOwnerAsync(Guid ownerId, string? status, CancellationToken cancellationToken = default)
    {
        var (conn, tx) = await GetConnectionAsync(cancellationToken);
        var sql = DetailSelectSql + " WHERE r.owner_id = @ownerId";
        if (!string.IsNullOrWhiteSpace(status))
            sql += " AND r.status = @status";
        sql += " ORDER BY r.requested_at DESC";

        var items = await conn.QueryAsync<RentalDetailRow>(new CommandDefinition(sql, new
        {
            ownerId,
            status = status?.ToUpperInvariant()
        }, tx, cancellationToken: cancellationToken));
        return items.ToList();
    }

    public async Task<IReadOnlyList<RentalDetailRow>> GetHistoryByRenterAsync(Guid renterId, CancellationToken cancellationToken = default)
    {
        var (conn, tx) = await GetConnectionAsync(cancellationToken);
        var sql = DetailSelectSql + """
             WHERE r.renter_id = @renterId
               AND r.status = ANY(@statuses)
             ORDER BY r.requested_at DESC
            """;
        var items = await conn.QueryAsync<RentalDetailRow>(new CommandDefinition(sql, new
        {
            renterId,
            statuses = new[] { "RETURNED", "REJECTED", "CANCELLED" }
        }, tx, cancellationToken: cancellationToken));
        return items.ToList();
    }

    public async Task<Rental> InsertAsync(Rental rental, CancellationToken cancellationToken = default)
    {
        var (conn, tx) = await GetConnectionAsync(cancellationToken);
        const string sql = """
            INSERT INTO rentals (
                rental_id, listing_id, renter_id, owner_id, quantity, rental_frequency, rental_period_count,
                rental_start_date, expected_return_date, rental_amount_per_period, deposit_per_copy,
                rental_total, deposit_total, total_payable, status, requested_at, created_at, updated_at)
            VALUES (
                @RentalId, @ListingId, @RenterId, @OwnerId, @Quantity, @RentalFrequency, @RentalPeriodCount,
                @RentalStartDate, @ExpectedReturnDate, @RentalAmountPerPeriod, @DepositPerCopy,
                @RentalTotal, @DepositTotal, @TotalPayable, @Status, @RequestedAt, @CreatedAt, @UpdatedAt)
            """;
        await conn.ExecuteAsync(new CommandDefinition(sql, rental, tx, cancellationToken: cancellationToken));
        return rental;
    }

    public async Task UpdateAsync(Rental rental, CancellationToken cancellationToken = default)
    {
        var (conn, tx) = await GetConnectionAsync(cancellationToken);
        const string sql = """
            UPDATE rentals SET
                status = @Status,
                actual_handover_date = @ActualHandoverDate,
                actual_return_date = @ActualReturnDate,
                approved_at = @ApprovedAt,
                rejected_at = @RejectedAt,
                cancelled_at = @CancelledAt,
                updated_at = @UpdatedAt
            WHERE rental_id = @RentalId
            """;
        await conn.ExecuteAsync(new CommandDefinition(sql, rental, tx, cancellationToken: cancellationToken));
    }

    public async Task InsertStatusHistoryAsync(Guid rentalId, string? previousStatus, string newStatus, Guid changedBy, string? remarks, CancellationToken cancellationToken = default)
    {
        var (conn, tx) = await GetConnectionAsync(cancellationToken);
        const string sql = """
            INSERT INTO rental_status_history (history_id, rental_id, previous_status, new_status, changed_by, remarks, changed_at)
            VALUES (@HistoryId, @RentalId, @PreviousStatus, @NewStatus, @ChangedBy, @Remarks, NOW())
            """;
        await conn.ExecuteAsync(new CommandDefinition(sql, new
        {
            HistoryId = Guid.NewGuid(),
            RentalId = rentalId,
            PreviousStatus = previousStatus,
            NewStatus = newStatus,
            ChangedBy = changedBy,
            Remarks = remarks
        }, tx, cancellationToken: cancellationToken));
    }

    public async Task<RenterDashboardStats> GetRenterStatsAsync(Guid renterId, CancellationToken cancellationToken = default)
    {
        var (conn, tx) = await GetConnectionAsync(cancellationToken);
        const string sql = """
            SELECT
                COUNT(*)::int AS TotalRequests,
                COUNT(*) FILTER (WHERE status IN ('REQUESTED','APPROVED','ACTIVE','OVERDUE'))::int AS CurrentRentals,
                COUNT(*) FILTER (WHERE status = 'RETURNED')::int AS ReturnedBooks,
                COALESCE((
                    SELECT COUNT(*)::int FROM payments p
                    WHERE p.user_id = @renterId AND p.payment_type = 'DEPOSIT'
                      AND p.payment_status IN ('PENDING','PAID','REFUND_PENDING')
                ), 0) AS PendingDeposits,
                COALESCE(SUM(rental_total), 0) AS TotalRentalCharges
            FROM rentals
            WHERE renter_id = @renterId
            """;
        return await conn.QuerySingleAsync<RenterDashboardStats>(
            new CommandDefinition(sql, new { renterId }, tx, cancellationToken: cancellationToken));
    }

    public async Task<OwnerDashboardStats> GetOwnerDashboardStatsAsync(Guid ownerId, CancellationToken cancellationToken = default)
    {
        var (conn, tx) = await GetConnectionAsync(cancellationToken);
        const string sql = """
            SELECT
                (SELECT COUNT(*)::int FROM book_listings WHERE owner_id = @ownerId) AS TotalBooksListed,
                (SELECT COUNT(*)::int FROM book_listings WHERE owner_id = @ownerId AND status = 'ACTIVE') AS ActiveListings,
                (SELECT COUNT(*)::int FROM book_listings WHERE owner_id = @ownerId AND status = 'INACTIVE') AS InactiveListings,
                COUNT(*)::int AS TotalRentalRequests,
                COUNT(*) FILTER (WHERE status IN ('ACTIVE','OVERDUE'))::int AS ActiveRentals,
                COUNT(*) FILTER (WHERE status = 'RETURNED')::int AS CompletedRentals,
                COALESCE(SUM(rental_total) FILTER (WHERE status IN ('ACTIVE','RETURNED','OVERDUE')), 0) AS TotalRentalIncome
            FROM rentals
            WHERE owner_id = @ownerId
            """;
        return await conn.QuerySingleAsync<OwnerDashboardStats>(
            new CommandDefinition(sql, new { ownerId }, tx, cancellationToken: cancellationToken));
    }
}
