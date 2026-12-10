using System.Globalization;
using LittleLeaf.Application.Abstractions.Email;
using LittleLeaf.Application.Abstractions.Persistence;
using LittleLeaf.Application.Email;
using LittleLeaf.Domain.Entities;
using Microsoft.Extensions.Logging;

namespace LittleLeaf.Application.Rentals;

public interface IRentalEmailNotifier
{
    Task NotifyRequestedAsync(RentalDto rental, CancellationToken cancellationToken = default);
    Task NotifyDecisionAsync(RentalDto rental, bool approved, string? remarks, CancellationToken cancellationToken = default);
}

/// <summary>
/// Builds rental placeholder values and sends the database-backed rental emails.
/// Never throws: any failure is logged so the rental request/decision is never failed or rolled back.
/// </summary>
public sealed class RentalEmailNotifier : IRentalEmailNotifier
{
    private const string AppName = "LittleLeaf";
    private const string NotProvided = "Not provided";

    private readonly IListingRepository _listingRepository;
    private readonly IUserRepository _userRepository;
    private readonly IBookRepository _bookRepository;
    private readonly ICommunityRepository _communityRepository;
    private readonly IUserAddressRepository _addressRepository;
    private readonly IEmailService _emailService;
    private readonly ILogger<RentalEmailNotifier> _logger;

    public RentalEmailNotifier(
        IListingRepository listingRepository,
        IUserRepository userRepository,
        IBookRepository bookRepository,
        ICommunityRepository communityRepository,
        IUserAddressRepository addressRepository,
        IEmailService emailService,
        ILogger<RentalEmailNotifier> logger)
    {
        _listingRepository = listingRepository;
        _userRepository = userRepository;
        _bookRepository = bookRepository;
        _communityRepository = communityRepository;
        _addressRepository = addressRepository;
        _emailService = emailService;
        _logger = logger;
    }

    /// <summary>RENTAL_REQUESTED: To owner, CC borrower.</summary>
    public async Task NotifyRequestedAsync(RentalDto rental, CancellationToken cancellationToken = default)
    {
        try
        {
            var context = await LoadContextAsync(rental, cancellationToken);
            if (context is null)
                return;

            await _emailService.SendTemplateAsync(
                EmailTemplateKeys.RentalRequested,
                context.Owner.Email,
                new[] { context.Renter.Email },
                BuildValues(context, remarks: null),
                cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to prepare rental request email for rental {RentalId}", rental.RentalId);
        }
    }

    /// <summary>RENTAL_APPROVED / RENTAL_REJECTED: To borrower, CC owner.</summary>
    public async Task NotifyDecisionAsync(RentalDto rental, bool approved, string? remarks, CancellationToken cancellationToken = default)
    {
        try
        {
            var context = await LoadContextAsync(rental, cancellationToken);
            if (context is null)
                return;

            await _emailService.SendTemplateAsync(
                approved ? EmailTemplateKeys.RentalApproved : EmailTemplateKeys.RentalRejected,
                context.Renter.Email,
                new[] { context.Owner.Email },
                BuildValues(context, EmailFormat.FirstNonBlank(remarks)),
                cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to prepare rental decision email for rental {RentalId}", rental.RentalId);
        }
    }

    private async Task<RentalEmailContext?> LoadContextAsync(RentalDto rental, CancellationToken cancellationToken)
    {
        var listing = await _listingRepository.GetByIdAsync(rental.ListingId, cancellationToken);
        var owner = await _userRepository.GetByIdAsync(rental.OwnerId, cancellationToken);
        var renter = await _userRepository.GetByIdAsync(rental.RenterId, cancellationToken);
        if (listing is null || owner is null || renter is null)
        {
            _logger.LogWarning("Rental email skipped for rental {RentalId}: listing or user not found", rental.RentalId);
            return null;
        }

        var book = await _bookRepository.GetByIdAsync(rental.BookId, cancellationToken);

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

        // Borrower: default address, else first saved address.
        var renterAddress = await _addressRepository.GetDefaultByUserIdAsync(renter.UserId, cancellationToken)
                            ?? (await _addressRepository.GetByUserIdAsync(renter.UserId, cancellationToken)).FirstOrDefault();

        return new RentalEmailContext(
            rental,
            listing,
            book?.Author ?? string.Empty,
            owner,
            renter,
            ownerCommunity,
            renterCommunity,
            ownerAddress,
            renterAddress);
    }

    private static Dictionary<string, string?> BuildValues(RentalEmailContext context, string? remarks)
    {
        var rental = context.Rental;
        var listing = context.Listing;
        var amountPerPeriod = rental.RentalAmountPerPeriod;
        var owner = BuildParty(context.Owner, context.OwnerCommunity, context.OwnerAddress);
        var renter = BuildParty(context.Renter, context.RenterCommunity, context.RenterAddress);

        return new Dictionary<string, string?>(StringComparer.Ordinal)
        {
            ["AppName"] = AppName,
            ["RentalId"] = rental.RentalId.ToString(),
            ["BookTitle"] = rental.BookTitle,
            ["BookAuthor"] = context.BookAuthor,
            ["BookCondition"] = EmailFormat.Condition(listing.Condition),
            ["BookCost"] = EmailFormat.Money(listing.BookCost),
            ["RentalAmount"] = amountPerPeriod <= 0 ? "Free" : EmailFormat.Money(amountPerPeriod),
            ["RentalFrequency"] = amountPerPeriod <= 0 ? null : EmailFormat.FrequencyLabel(rental.RentalFrequency),
            ["DepositAmount"] = EmailFormat.Money(rental.DepositTotal),
            ["TotalPayable"] = EmailFormat.Money(rental.TotalPayable),
            ["Quantity"] = rental.Quantity.ToString(CultureInfo.InvariantCulture),
            ["StartDate"] = EmailFormat.Date(rental.RentalStartDate),
            ["ExpectedReturnDate"] = EmailFormat.Date(rental.ExpectedReturnDate),
            ["OwnerName"] = owner.FullName,
            ["OwnerEmail"] = owner.Email,
            ["OwnerPhone"] = owner.Phone,
            ["OwnerCommunity"] = owner.Community,
            ["OwnerAddress"] = owner.Address,
            ["RequesterName"] = renter.FullName,
            ["RequesterEmail"] = renter.Email,
            ["RequesterPhone"] = renter.Phone,
            ["RequesterCommunity"] = renter.Community,
            ["RequesterAddress"] = renter.Address,
            ["Remarks"] = remarks
        };
    }

    private static PartyValues BuildParty(User user, Community? community, UserAddress? address)
    {
        var fullName = string.IsNullOrWhiteSpace(user.LastName)
            ? user.FirstName
            : $"{user.FirstName} {user.LastName}";

        var city = EmailFormat.FirstNonBlank(address?.City, community?.City);
        var state = EmailFormat.FirstNonBlank(address?.State, community?.State);
        var postal = EmailFormat.FirstNonBlank(address?.PostalCode, community?.PostalCode);

        var lines = new List<string>();
        if (address is not null)
        {
            AddIfPresent(lines, address.AddressLine1);
            AddIfPresent(lines, address.AddressLine2);
        }
        else if (community is not null)
        {
            // No personal address on file: fall back to the community's address line.
            AddIfPresent(lines, community.AddressLine1);
        }

        AddIfPresent(lines, EmailFormat.JoinNonBlank(" ", EmailFormat.JoinNonBlank(", ", city, state), postal));

        return new PartyValues(
            fullName,
            user.Email,
            EmailFormat.FirstNonBlank(user.MobileNumber) ?? NotProvided,
            EmailFormat.FirstNonBlank(community?.Name) ?? NotProvided,
            lines.Count == 0 ? NotProvided : string.Join(", ", lines));
    }

    private static void AddIfPresent(List<string> lines, string? value)
    {
        if (!string.IsNullOrWhiteSpace(value))
            lines.Add(value.Trim());
    }

    private sealed record PartyValues(string FullName, string Email, string Phone, string Community, string Address);

    private sealed record RentalEmailContext(
        RentalDto Rental,
        BookListing Listing,
        string BookAuthor,
        User Owner,
        User Renter,
        Community? OwnerCommunity,
        Community? RenterCommunity,
        UserAddress? OwnerAddress,
        UserAddress? RenterAddress);
}
