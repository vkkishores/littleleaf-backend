using LittleLeaf.Application.Abstractions.Email;
using LittleLeaf.Application.Abstractions.Persistence;
using LittleLeaf.Application.Common;
using LittleLeaf.Domain.Entities;
using LittleLeaf.Domain.Enums;
using LittleLeaf.Domain.Exceptions;
using LittleLeaf.Domain.Rentals;
using Microsoft.Extensions.Logging;

namespace LittleLeaf.Application.Rentals;

public interface IRentalService
{
    Task<RentalDto> CreateAsync(CreateRentalRequest request, CancellationToken cancellationToken = default);
    Task<RentalDto> GetByIdAsync(Guid rentalId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<RentalDto>> GetMyRentalsAsync(string? statusGroup, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<RentalDto>> GetOwnerRequestsAsync(string? status, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<RentalDto>> GetHistoryAsync(CancellationToken cancellationToken = default);
    Task<RentalDto> ApproveAsync(Guid rentalId, RentalActionRequest? request, CancellationToken cancellationToken = default);
    Task<RentalDto> RejectAsync(Guid rentalId, RentalActionRequest? request, CancellationToken cancellationToken = default);
    Task<RentalDto> CancelAsync(Guid rentalId, RentalActionRequest? request, CancellationToken cancellationToken = default);
    Task<RentalDto> HandoverAsync(Guid rentalId, RentalActionRequest? request, CancellationToken cancellationToken = default);
    Task<RentalDto> ReturnAsync(Guid rentalId, RentalActionRequest? request, CancellationToken cancellationToken = default);
}

public sealed class RentalService : IRentalService
{
    private const int DefaultRentalDays = 7;

    private readonly IRentalRepository _rentalRepository;
    private readonly IListingRepository _listingRepository;
    private readonly IPaymentRepository _paymentRepository;
    private readonly INotificationRepository _notificationRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUserService _currentUser;
    private readonly IUserRepository _userRepository;
    private readonly IBookRepository _bookRepository;
    private readonly ICommunityRepository _communityRepository;
    private readonly IUserAddressRepository _addressRepository;
    private readonly IEmailSender _emailSender;
    private readonly ILogger<RentalService> _logger;

    public RentalService(
        IRentalRepository rentalRepository,
        IListingRepository listingRepository,
        IPaymentRepository paymentRepository,
        INotificationRepository notificationRepository,
        IUnitOfWork unitOfWork,
        ICurrentUserService currentUser,
        IUserRepository userRepository,
        IBookRepository bookRepository,
        ICommunityRepository communityRepository,
        IUserAddressRepository addressRepository,
        IEmailSender emailSender,
        ILogger<RentalService> logger)
    {
        _rentalRepository = rentalRepository;
        _listingRepository = listingRepository;
        _paymentRepository = paymentRepository;
        _notificationRepository = notificationRepository;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
        _userRepository = userRepository;
        _bookRepository = bookRepository;
        _communityRepository = communityRepository;
        _addressRepository = addressRepository;
        _emailSender = emailSender;
        _logger = logger;
    }

    public async Task<RentalDto> CreateAsync(CreateRentalRequest request, CancellationToken cancellationToken = default)
    {
        var renterId = _currentUser.GetRequiredUserId();
        var listing = await _listingRepository.GetByIdAsync(request.ListingId, cancellationToken)
                      ?? throw new NotFoundException("Listing not found.");

        if (!string.Equals(listing.Status, ListingStatus.Active, StringComparison.OrdinalIgnoreCase))
            throw new ConflictException("Only active listings can receive rental requests.");

        if (listing.OwnerId == renterId)
            throw new ConflictException("A user cannot rent their own book.");

        // Optional request fields with defaults.
        var quantity = request.Quantity ?? 1;
        if (quantity <= 0)
            throw new ValidationException("Requested quantity must be greater than zero.");

        if (quantity > listing.AvailableQuantity)
            throw new ConflictException("Requested quantity exceeds available quantity.");

        var rentalStartDate = request.RentalStartDate ?? DateOnly.FromDateTime(DateTime.UtcNow);
        // Default return date is 7 days out, unless a rental period count was given (then pricing derives it).
        DateOnly? expectedReturnDate = request.ExpectedReturnDate;
        if (expectedReturnDate is null && request.RentalPeriodCount is null)
            expectedReturnDate = rentalStartDate.AddDays(DefaultRentalDays);

        var pricing = RentalPricing.Calculate(
            listing.RentalAmount,
            listing.DepositAmount,
            listing.RentalFrequency,
            quantity,
            rentalStartDate,
            expectedReturnDate,
            request.RentalPeriodCount);

        await _unitOfWork.BeginAsync(cancellationToken);
        try
        {
            var rental = new Rental
            {
                RentalId = Guid.NewGuid(),
                ListingId = listing.ListingId,
                RenterId = renterId,
                OwnerId = listing.OwnerId,
                Quantity = quantity,
                RentalFrequency = listing.RentalFrequency,
                RentalPeriodCount = pricing.PeriodCount,
                RentalStartDate = rentalStartDate,
                ExpectedReturnDate = pricing.ExpectedReturnDate,
                RentalAmountPerPeriod = pricing.RentalAmountPerPeriod,
                DepositPerCopy = pricing.DepositPerCopy,
                RentalTotal = pricing.RentalTotal,
                DepositTotal = pricing.DepositTotal,
                TotalPayable = pricing.TotalPayable,
                Status = RentalStatus.Requested,
                RequestedAt = DateTimeOffset.UtcNow,
                CreatedAt = DateTimeOffset.UtcNow,
                UpdatedAt = DateTimeOffset.UtcNow
            };

            rental = await _rentalRepository.InsertAsync(rental, cancellationToken);
            await _rentalRepository.InsertStatusHistoryAsync(rental.RentalId, null, RentalStatus.Requested, renterId, "Rental requested", cancellationToken);

            if (pricing.RentalTotal > 0)
            {
                await _paymentRepository.InsertAsync(new Payment
                {
                    PaymentId = Guid.NewGuid(),
                    RentalId = rental.RentalId,
                    UserId = renterId,
                    PaymentType = PaymentType.RentalCharge,
                    Amount = pricing.RentalTotal,
                    PaymentStatus = PaymentStatus.Pending,
                    CreatedAt = DateTimeOffset.UtcNow,
                    UpdatedAt = DateTimeOffset.UtcNow
                }, cancellationToken);
            }

            if (pricing.DepositTotal > 0)
            {
                await _paymentRepository.InsertAsync(new Payment
                {
                    PaymentId = Guid.NewGuid(),
                    RentalId = rental.RentalId,
                    UserId = renterId,
                    PaymentType = PaymentType.Deposit,
                    Amount = pricing.DepositTotal,
                    PaymentStatus = PaymentStatus.Pending,
                    CreatedAt = DateTimeOffset.UtcNow,
                    UpdatedAt = DateTimeOffset.UtcNow
                }, cancellationToken);
            }

            await _notificationRepository.InsertAsync(new Notification
            {
                NotificationId = Guid.NewGuid(),
                UserId = listing.OwnerId,
                Title = "New rental request",
                Message = "You have received a new rental request.",
                NotificationType = "RENTAL_REQUESTED",
                ReferenceId = rental.RentalId,
                CreatedAt = DateTimeOffset.UtcNow
            }, cancellationToken);

            await _unitOfWork.CommitAsync(cancellationToken);
            var dto = await GetRequiredDtoAsync(rental.RentalId, cancellationToken);

            // Post-commit: never fails or rolls back the request.
            await TrySendRentalRequestEmailAsync(listing, dto, renterId, cancellationToken);
            return dto;
        }
        catch
        {
            await _unitOfWork.RollbackAsync(cancellationToken);
            throw;
        }
    }

    private async Task TrySendRentalRequestEmailAsync(BookListing listing, RentalDto rental, Guid renterId, CancellationToken cancellationToken)
    {
        try
        {
            var owner = await _userRepository.GetByIdAsync(listing.OwnerId, cancellationToken);
            var renter = await _userRepository.GetByIdAsync(renterId, cancellationToken);
            if (owner is null || renter is null)
            {
                _logger.LogWarning("Rental request email skipped for rental {RentalId}: owner or renter not found", rental.RentalId);
                return;
            }

            var book = await _bookRepository.GetByIdAsync(listing.BookId, cancellationToken);

            var ownerCommunity = owner.CommunityId is Guid ownerCommunityId
                ? await _communityRepository.GetByIdAsync(ownerCommunityId, cancellationToken)
                : null;
            var renterCommunity = renter.CommunityId is Guid renterCommunityId
                ? await _communityRepository.GetByIdAsync(renterCommunityId, cancellationToken)
                : null;

            // Owner: pickup address of the listing, else owner's default address.
            var ownerAddress = (listing.PickupAddressId is Guid pickupId
                                   ? await _addressRepository.GetByIdAsync(pickupId, cancellationToken)
                                   : null)
                               ?? await _addressRepository.GetDefaultByUserIdAsync(owner.UserId, cancellationToken);

            // Requester: default address, else first saved address.
            var renterAddress = await _addressRepository.GetDefaultByUserIdAsync(renter.UserId, cancellationToken)
                                ?? (await _addressRepository.GetByUserIdAsync(renter.UserId, cancellationToken)).FirstOrDefault();

            var data = new RentalRequestEmailData(
                rental.RentalId,
                rental.RequestedAt,
                rental.BookTitle,
                book?.Author ?? string.Empty,
                listing.Condition,
                listing.BookCost,
                listing.RentalAmount,
                listing.RentalFrequency,
                listing.DepositAmount,
                rental.Quantity,
                rental.RentalStartDate,
                rental.ExpectedReturnDate,
                RentalRequestEmailComposer.BuildParty(owner, ownerCommunity, ownerAddress),
                RentalRequestEmailComposer.BuildParty(renter, renterCommunity, renterAddress));

            await _emailSender.SendAsync(RentalRequestEmailComposer.Compose(data), cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send rental request email for rental {RentalId}", rental.RentalId);
        }
    }

    public async Task<RentalDto> GetByIdAsync(Guid rentalId, CancellationToken cancellationToken = default)
    {
        var dto = await GetRequiredDtoAsync(rentalId, cancellationToken);
        var userId = _currentUser.GetRequiredUserId();
        if (dto.RenterId != userId && dto.OwnerId != userId &&
            !string.Equals(_currentUser.Role, UserRole.Admin, StringComparison.OrdinalIgnoreCase))
        {
            throw new ForbiddenException("You cannot view this rental.");
        }

        return dto;
    }

    public async Task<IReadOnlyList<RentalDto>> GetMyRentalsAsync(string? statusGroup, CancellationToken cancellationToken = default)
    {
        var rows = await _rentalRepository.GetByRenterAsync(_currentUser.GetRequiredUserId(), statusGroup, cancellationToken);
        return rows.Select(ToDto).ToList();
    }

    public async Task<IReadOnlyList<RentalDto>> GetOwnerRequestsAsync(string? status, CancellationToken cancellationToken = default)
    {
        var rows = await _rentalRepository.GetByOwnerAsync(_currentUser.GetRequiredUserId(), status, cancellationToken);
        return rows.Select(ToDto).ToList();
    }

    public async Task<IReadOnlyList<RentalDto>> GetHistoryAsync(CancellationToken cancellationToken = default)
    {
        var rows = await _rentalRepository.GetHistoryByRenterAsync(_currentUser.GetRequiredUserId(), cancellationToken);
        return rows.Select(ToDto).ToList();
    }

    public async Task<RentalDto> ApproveAsync(Guid rentalId, RentalActionRequest? request, CancellationToken cancellationToken = default)
    {
        return await TransitionAsync(rentalId, RentalStatus.Approved, ownerOnly: true, releaseOnFail: false, reserveOnApprove: true, request?.Remarks, cancellationToken);
    }

    public async Task<RentalDto> RejectAsync(Guid rentalId, RentalActionRequest? request, CancellationToken cancellationToken = default)
    {
        return await TransitionAsync(rentalId, RentalStatus.Rejected, ownerOnly: true, releaseOnFail: false, reserveOnApprove: false, request?.Remarks, cancellationToken);
    }

    public async Task<RentalDto> CancelAsync(Guid rentalId, RentalActionRequest? request, CancellationToken cancellationToken = default)
    {
        var rental = await _rentalRepository.GetByIdAsync(rentalId, cancellationToken)
                     ?? throw new NotFoundException("Rental not found.");
        var userId = _currentUser.GetRequiredUserId();
        if (rental.RenterId != userId && rental.OwnerId != userId)
            throw new ForbiddenException("Only the renter or owner can cancel this rental.");

        return await TransitionAsync(rentalId, RentalStatus.Cancelled, ownerOnly: false, releaseOnFail: true, reserveOnApprove: false, request?.Remarks, cancellationToken, skipOwnershipCheck: true);
    }

    public async Task<RentalDto> HandoverAsync(Guid rentalId, RentalActionRequest? request, CancellationToken cancellationToken = default)
    {
        return await TransitionAsync(rentalId, RentalStatus.Active, ownerOnly: true, releaseOnFail: false, reserveOnApprove: false, request?.Remarks, cancellationToken);
    }

    public async Task<RentalDto> ReturnAsync(Guid rentalId, RentalActionRequest? request, CancellationToken cancellationToken = default)
    {
        var rental = await _rentalRepository.GetByIdAsync(rentalId, cancellationToken)
                     ?? throw new NotFoundException("Rental not found.");
        var userId = _currentUser.GetRequiredUserId();
        if (rental.OwnerId != userId && rental.RenterId != userId)
            throw new ForbiddenException("Only the owner or renter can confirm return.");

        return await TransitionAsync(rentalId, RentalStatus.Returned, ownerOnly: false, releaseOnFail: true, reserveOnApprove: false, request?.Remarks, cancellationToken, skipOwnershipCheck: true, markRefund: true);
    }

    private async Task<RentalDto> TransitionAsync(
        Guid rentalId,
        string newStatus,
        bool ownerOnly,
        bool releaseOnFail,
        bool reserveOnApprove,
        string? remarks,
        CancellationToken cancellationToken,
        bool skipOwnershipCheck = false,
        bool markRefund = false)
    {
        await _unitOfWork.BeginAsync(cancellationToken);
        try
        {
            var rental = await _rentalRepository.GetByIdAsync(rentalId, cancellationToken)
                         ?? throw new NotFoundException("Rental not found.");

            var userId = _currentUser.GetRequiredUserId();
            if (!skipOwnershipCheck)
            {
                if (ownerOnly && rental.OwnerId != userId)
                    throw new ForbiddenException("Only the listing owner can perform this action.");
            }

            RentalStateMachine.EnsureCanTransition(rental.Status, newStatus);
            var previous = rental.Status;

            if (reserveOnApprove)
            {
                var reserved = await _listingRepository.TryReserveQuantityAsync(rental.ListingId, rental.Quantity, cancellationToken);
                if (!reserved)
                    throw new ConflictException("Insufficient available quantity to approve this rental.");
                rental.ApprovedAt = DateTimeOffset.UtcNow;
            }

            if (newStatus == RentalStatus.Rejected)
                rental.RejectedAt = DateTimeOffset.UtcNow;

            if (newStatus == RentalStatus.Cancelled)
            {
                rental.CancelledAt = DateTimeOffset.UtcNow;
                if (string.Equals(previous, RentalStatus.Approved, StringComparison.OrdinalIgnoreCase))
                    await _listingRepository.ReleaseQuantityAsync(rental.ListingId, rental.Quantity, cancellationToken);
            }

            if (newStatus == RentalStatus.Active)
                rental.ActualHandoverDate = DateTimeOffset.UtcNow;

            if (newStatus == RentalStatus.Returned)
            {
                if (rental.ActualReturnDate is not null)
                    throw new ConflictException("This rental has already been returned.");

                rental.ActualReturnDate = DateTimeOffset.UtcNow;
                if (string.Equals(previous, RentalStatus.Active, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(previous, RentalStatus.Overdue, StringComparison.OrdinalIgnoreCase))
                {
                    await _listingRepository.ReleaseQuantityAsync(rental.ListingId, rental.Quantity, cancellationToken);
                }

                if (markRefund)
                    await _paymentRepository.MarkDepositRefundPendingAsync(rental.RentalId, cancellationToken);
            }

            rental.Status = newStatus;
            rental.UpdatedAt = DateTimeOffset.UtcNow;
            await _rentalRepository.UpdateAsync(rental, cancellationToken);
            await _rentalRepository.InsertStatusHistoryAsync(rental.RentalId, previous, newStatus, userId, remarks, cancellationToken);

            await NotifyTransitionAsync(rental, newStatus, cancellationToken);
            await _unitOfWork.CommitAsync(cancellationToken);
            return await GetRequiredDtoAsync(rental.RentalId, cancellationToken);
        }
        catch
        {
            await _unitOfWork.RollbackAsync(cancellationToken);
            throw;
        }
    }

    private async Task NotifyTransitionAsync(Rental rental, string newStatus, CancellationToken cancellationToken)
    {
        var (userId, title, message, type) = newStatus switch
        {
            RentalStatus.Approved => (rental.RenterId, "Rental approved", "Your rental request was approved.", "RENTAL_APPROVED"),
            RentalStatus.Rejected => (rental.RenterId, "Rental rejected", "Your rental request was rejected.", "RENTAL_REJECTED"),
            RentalStatus.Cancelled => (rental.OwnerId == _currentUser.UserId ? rental.RenterId : rental.OwnerId, "Rental cancelled", "A rental was cancelled.", "RENTAL_CANCELLED"),
            RentalStatus.Active => (rental.RenterId, "Book handed over", "Book handover was confirmed.", "RENTAL_HANDOVER"),
            RentalStatus.Returned => (rental.RenterId, "Book returned", "Book return was confirmed.", "RENTAL_RETURNED"),
            _ => (Guid.Empty, "", "", "")
        };

        if (userId == Guid.Empty)
            return;

        await _notificationRepository.InsertAsync(new Notification
        {
            NotificationId = Guid.NewGuid(),
            UserId = userId,
            Title = title,
            Message = message,
            NotificationType = type,
            ReferenceId = rental.RentalId,
            CreatedAt = DateTimeOffset.UtcNow
        }, cancellationToken);
    }

    private async Task<RentalDto> GetRequiredDtoAsync(Guid rentalId, CancellationToken cancellationToken)
    {
        var row = await _rentalRepository.GetDetailByIdAsync(rentalId, cancellationToken)
                  ?? throw new NotFoundException("Rental not found.");
        return ToDto(row);
    }

    private static RentalDto ToDto(RentalDetailRow row)
    {
        static string Name(string first, string? last) =>
            string.IsNullOrWhiteSpace(last) ? first : $"{first} {last}";

        return new RentalDto(
            row.RentalId,
            row.ListingId,
            row.BookId,
            row.BookTitle,
            row.BookCoverImageUrl,
            row.RenterId,
            Name(row.RenterFirstName, row.RenterLastName),
            row.OwnerId,
            Name(row.OwnerFirstName, row.OwnerLastName),
            row.Quantity,
            row.RentalFrequency,
            row.RentalPeriodCount,
            row.RentalStartDate,
            row.ExpectedReturnDate,
            row.ActualHandoverDate,
            row.ActualReturnDate,
            row.RentalAmountPerPeriod,
            row.DepositPerCopy,
            row.RentalTotal,
            row.DepositTotal,
            row.TotalPayable,
            row.Status,
            row.RequestedAt);
    }
}
