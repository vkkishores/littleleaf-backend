using LittleLeaf.Application.Abstractions.Persistence;
using LittleLeaf.Application.Common;
using LittleLeaf.Domain.Enums;
using LittleLeaf.Domain.Exceptions;

namespace LittleLeaf.Application.Dashboards;

public sealed record OwnerDashboardDto(
    int TotalBooksListed,
    int ActiveListings,
    int InactiveListings,
    int TotalRentalRequests,
    int ActiveRentals,
    int CompletedRentals,
    decimal TotalRentalIncomeTracked);

public sealed record RenterDashboardDto(
    int TotalRentalRequests,
    int CurrentRentals,
    int ReturnedBooks,
    int PendingDeposits,
    decimal TotalRentalChargesTracked);

public interface IDashboardService
{
    Task<OwnerDashboardDto> GetOwnerAsync(CancellationToken cancellationToken = default);
    Task<RenterDashboardDto> GetRenterAsync(CancellationToken cancellationToken = default);
    Task<object> GetAdminAsync(CancellationToken cancellationToken = default);
}

public sealed class DashboardService : IDashboardService
{
    private readonly IRentalRepository _rentalRepository;
    private readonly ICurrentUserService _currentUser;

    public DashboardService(IRentalRepository rentalRepository, ICurrentUserService currentUser)
    {
        _rentalRepository = rentalRepository;
        _currentUser = currentUser;
    }

    public async Task<OwnerDashboardDto> GetOwnerAsync(CancellationToken cancellationToken = default)
    {
        var stats = await _rentalRepository.GetOwnerDashboardStatsAsync(_currentUser.GetRequiredUserId(), cancellationToken);
        return new OwnerDashboardDto(
            stats.TotalBooksListed,
            stats.ActiveListings,
            stats.InactiveListings,
            stats.TotalRentalRequests,
            stats.ActiveRentals,
            stats.CompletedRentals,
            stats.TotalRentalIncome);
    }

    public async Task<RenterDashboardDto> GetRenterAsync(CancellationToken cancellationToken = default)
    {
        var stats = await _rentalRepository.GetRenterStatsAsync(_currentUser.GetRequiredUserId(), cancellationToken);
        return new RenterDashboardDto(
            stats.TotalRequests,
            stats.CurrentRentals,
            stats.ReturnedBooks,
            stats.PendingDeposits,
            stats.TotalRentalCharges);
    }

    public Task<object> GetAdminAsync(CancellationToken cancellationToken = default)
    {
        if (!string.Equals(_currentUser.Role, UserRole.Admin, StringComparison.OrdinalIgnoreCase))
            throw new ForbiddenException("Administrator access required.");

        return Task.FromResult<object>(new
        {
            Message = "Administrator dashboard will be implemented in a later phase."
        });
    }
}
