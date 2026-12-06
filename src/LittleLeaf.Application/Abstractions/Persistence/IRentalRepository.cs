using LittleLeaf.Domain.Entities;

namespace LittleLeaf.Application.Abstractions.Persistence;

public interface IRentalRepository
{
    Task<Rental?> GetByIdAsync(Guid rentalId, CancellationToken cancellationToken = default);
    Task<RentalDetailRow?> GetDetailByIdAsync(Guid rentalId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<RentalDetailRow>> GetByRenterAsync(Guid renterId, string? statusGroup, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<RentalDetailRow>> GetByOwnerAsync(Guid ownerId, string? status, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<RentalDetailRow>> GetHistoryByRenterAsync(Guid renterId, CancellationToken cancellationToken = default);
    Task<Rental> InsertAsync(Rental rental, CancellationToken cancellationToken = default);
    Task UpdateAsync(Rental rental, CancellationToken cancellationToken = default);
    Task InsertStatusHistoryAsync(Guid rentalId, string? previousStatus, string newStatus, Guid changedBy, string? remarks, CancellationToken cancellationToken = default);
    Task<RenterDashboardStats> GetRenterStatsAsync(Guid renterId, CancellationToken cancellationToken = default);
    Task<OwnerDashboardStats> GetOwnerDashboardStatsAsync(Guid ownerId, CancellationToken cancellationToken = default);
}

public sealed class RentalDetailRow
{
    public Guid RentalId { get; set; }
    public Guid ListingId { get; set; }
    public Guid BookId { get; set; }
    public string BookTitle { get; set; } = string.Empty;
    public string? BookCoverImageUrl { get; set; }
    public Guid RenterId { get; set; }
    public string RenterFirstName { get; set; } = string.Empty;
    public string? RenterLastName { get; set; }
    public Guid OwnerId { get; set; }
    public string OwnerFirstName { get; set; } = string.Empty;
    public string? OwnerLastName { get; set; }
    public int Quantity { get; set; }
    public string RentalFrequency { get; set; } = string.Empty;
    public int RentalPeriodCount { get; set; }
    public DateOnly RentalStartDate { get; set; }
    public DateOnly ExpectedReturnDate { get; set; }
    public DateTimeOffset? ActualHandoverDate { get; set; }
    public DateTimeOffset? ActualReturnDate { get; set; }
    public decimal RentalAmountPerPeriod { get; set; }
    public decimal DepositPerCopy { get; set; }
    public decimal RentalTotal { get; set; }
    public decimal DepositTotal { get; set; }
    public decimal TotalPayable { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTimeOffset RequestedAt { get; set; }
}

public sealed class RenterDashboardStats
{
    public int TotalRequests { get; set; }
    public int CurrentRentals { get; set; }
    public int ReturnedBooks { get; set; }
    public int PendingDeposits { get; set; }
    public decimal TotalRentalCharges { get; set; }
}

public sealed class OwnerDashboardStats
{
    public int TotalBooksListed { get; set; }
    public int ActiveListings { get; set; }
    public int InactiveListings { get; set; }
    public int TotalRentalRequests { get; set; }
    public int ActiveRentals { get; set; }
    public int CompletedRentals { get; set; }
    public decimal TotalRentalIncome { get; set; }
}
