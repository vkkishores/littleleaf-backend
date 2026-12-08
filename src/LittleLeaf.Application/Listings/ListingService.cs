using LittleLeaf.Application.Abstractions.Persistence;
using LittleLeaf.Application.Abstractions.Storage;
using LittleLeaf.Application.Common;
using LittleLeaf.Domain.Entities;
using LittleLeaf.Domain.Enums;
using LittleLeaf.Domain.Exceptions;

namespace LittleLeaf.Application.Listings;

public interface IListingService
{
    Task<ListingDto> CreateAsync(CreateListingRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ListingDto>> GetMyListingsAsync(string? status, string? search, CancellationToken cancellationToken = default);
    Task<ListingDto> GetByIdAsync(Guid listingId, CancellationToken cancellationToken = default);
    Task<ListingDto> UpdateAsync(Guid listingId, UpdateListingRequest request, CancellationToken cancellationToken = default);
    Task<ListingDto> UpdateStatusAsync(Guid listingId, UpdateListingStatusRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid listingId, CancellationToken cancellationToken = default);
    Task<ListingImageDto> AddImageAsync(Guid listingId, Stream content, string fileName, string contentType, bool isCover, CancellationToken cancellationToken = default);
    Task RemoveImageAsync(Guid listingId, Guid imageId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ListingImageDto>> SetCoverImageAsync(Guid listingId, Guid imageId, CancellationToken cancellationToken = default);
    Task<OwnerListingSummaryDto> GetMySummaryAsync(CancellationToken cancellationToken = default);
}

public sealed class ListingService : IListingService
{
    private readonly IListingRepository _listingRepository;
    private readonly IListingImageRepository _imageRepository;
    private readonly IBookRepository _bookRepository;
    private readonly IUserAddressRepository _addressRepository;
    private readonly IFileStorage _fileStorage;
    private readonly ICurrentUserService _currentUser;
    private readonly IUnitOfWork _unitOfWork;

    public ListingService(
        IListingRepository listingRepository,
        IListingImageRepository imageRepository,
        IBookRepository bookRepository,
        IUserAddressRepository addressRepository,
        IFileStorage fileStorage,
        ICurrentUserService currentUser,
        IUnitOfWork unitOfWork)
    {
        _listingRepository = listingRepository;
        _imageRepository = imageRepository;
        _bookRepository = bookRepository;
        _addressRepository = addressRepository;
        _fileStorage = fileStorage;
        _currentUser = currentUser;
        _unitOfWork = unitOfWork;
    }

    public async Task<ListingDto> CreateAsync(CreateListingRequest request, CancellationToken cancellationToken = default)
    {
        var ownerId = _currentUser.GetRequiredUserId();
        await ValidateListingDataAsync(request.BookId, request.PickupAddressId, request.Condition, request.RentalFrequency,
            request.BookCost, request.RentalAmount, request.DepositAmount, request.TotalQuantity, request.TotalQuantity, ownerId, cancellationToken);

        var status = string.IsNullOrWhiteSpace(request.Status) ? ListingStatus.Draft : request.Status.ToUpperInvariant();
        if (!ListingStatus.IsValid(status))
            throw new ValidationException("Invalid listing status.");

        if (status == ListingStatus.Active)
            EnsureCanActivate(request.BookId, request.RentalAmount, request.TotalQuantity, request.Condition, request.RentalFrequency);

        var listing = new BookListing
        {
            ListingId = Guid.NewGuid(),
            BookId = request.BookId,
            OwnerId = ownerId,
            PickupAddressId = request.PickupAddressId,
            Condition = request.Condition.ToUpperInvariant(),
            BookCost = request.BookCost,
            RentalAmount = request.RentalAmount,
            RentalFrequency = request.RentalFrequency.ToUpperInvariant(),
            DepositAmount = request.DepositAmount,
            TotalQuantity = request.TotalQuantity,
            AvailableQuantity = request.TotalQuantity,
            Status = status,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };

        listing = await _listingRepository.InsertAsync(listing, cancellationToken);
        return await ToDtoAsync(listing, cancellationToken);
    }

    public async Task<IReadOnlyList<ListingDto>> GetMyListingsAsync(string? status, string? search, CancellationToken cancellationToken = default)
    {
        var ownerId = _currentUser.GetRequiredUserId();
        var listings = await _listingRepository.GetByOwnerIdAsync(ownerId, status, search, cancellationToken);
        var result = new List<ListingDto>();
        foreach (var listing in listings)
            result.Add(await ToDtoAsync(listing, cancellationToken));
        return result;
    }

    public async Task<ListingDto> GetByIdAsync(Guid listingId, CancellationToken cancellationToken = default)
    {
        var listing = await _listingRepository.GetByIdAsync(listingId, cancellationToken)
                      ?? throw new NotFoundException("Listing not found.");
        return await ToDtoAsync(listing, cancellationToken);
    }

    public async Task<ListingDto> UpdateAsync(Guid listingId, UpdateListingRequest request, CancellationToken cancellationToken = default)
    {
        var listing = await GetOwnedListingAsync(listingId, cancellationToken);
        await ValidateListingDataAsync(listing.BookId, request.PickupAddressId, request.Condition, request.RentalFrequency,
            request.BookCost, request.RentalAmount, request.DepositAmount, request.TotalQuantity, request.AvailableQuantity,
            listing.OwnerId, cancellationToken);

        listing.PickupAddressId = request.PickupAddressId;
        listing.Condition = request.Condition.ToUpperInvariant();
        listing.BookCost = request.BookCost;
        listing.RentalAmount = request.RentalAmount;
        listing.RentalFrequency = request.RentalFrequency.ToUpperInvariant();
        listing.DepositAmount = request.DepositAmount;
        listing.TotalQuantity = request.TotalQuantity;
        listing.AvailableQuantity = request.AvailableQuantity;
        listing.UpdatedAt = DateTimeOffset.UtcNow;

        await _listingRepository.UpdateAsync(listing, cancellationToken);
        return await ToDtoAsync(listing, cancellationToken);
    }

    public async Task<ListingDto> UpdateStatusAsync(Guid listingId, UpdateListingStatusRequest request, CancellationToken cancellationToken = default)
    {
        var listing = await GetOwnedListingAsync(listingId, cancellationToken);
        var status = request.Status.ToUpperInvariant();
        if (!ListingStatus.IsValid(status))
            throw new ValidationException("Invalid listing status.");

        if (status == ListingStatus.Active)
            EnsureCanActivate(listing.BookId, listing.RentalAmount, listing.TotalQuantity, listing.Condition, listing.RentalFrequency);

        listing.Status = status;
        listing.UpdatedAt = DateTimeOffset.UtcNow;
        await _listingRepository.UpdateAsync(listing, cancellationToken);
        return await ToDtoAsync(listing, cancellationToken);
    }

    public async Task DeleteAsync(Guid listingId, CancellationToken cancellationToken = default)
    {
        var listing = await GetOwnedListingAsync(listingId, cancellationToken);
        if (await _listingRepository.HasBlockingRentalsAsync(listingId, cancellationToken))
            throw new ConflictException("A listing with active rentals cannot be deleted.");

        await _listingRepository.DeleteAsync(listingId, cancellationToken);
    }

    public async Task<ListingImageDto> AddImageAsync(Guid listingId, Stream content, string fileName, string contentType, bool isCover, CancellationToken cancellationToken = default)
    {
        await GetOwnedListingAsync(listingId, cancellationToken);
        var stored = await _fileStorage.SaveAsync(content, fileName, contentType, cancellationToken);
        var images = await _imageRepository.GetByListingIdAsync(listingId, cancellationToken);
        var image = new ListingImage
        {
            ImageId = Guid.NewGuid(),
            ListingId = listingId,
            ImageUrl = stored.PublicUrl,
            StorageKey = stored.StorageKey,
            DisplayOrder = images.Count,
            IsCover = isCover || images.Count == 0,
            CreatedAt = DateTimeOffset.UtcNow
        };
        image = await _imageRepository.InsertAsync(image, cancellationToken);
        return new ListingImageDto(image.ImageId, image.ListingId, image.ImageUrl, image.DisplayOrder, image.IsCover);
    }

    public async Task RemoveImageAsync(Guid listingId, Guid imageId, CancellationToken cancellationToken = default)
    {
        await GetOwnedListingAsync(listingId, cancellationToken);
        var image = await _imageRepository.GetByIdAsync(imageId, cancellationToken)
                    ?? throw new NotFoundException("Image not found.");
        if (image.ListingId != listingId)
            throw new NotFoundException("Image not found for listing.");

        if (!string.IsNullOrWhiteSpace(image.StorageKey))
            await _fileStorage.DeleteAsync(image.StorageKey, cancellationToken);

        await _imageRepository.DeleteAsync(imageId, cancellationToken);
    }

    public async Task<IReadOnlyList<ListingImageDto>> SetCoverImageAsync(
        Guid listingId,
        Guid imageId,
        CancellationToken cancellationToken = default)
    {
        await GetOwnedListingAsync(listingId, cancellationToken);

        var image = await _imageRepository.GetByIdAsync(imageId, cancellationToken)
                    ?? throw new NotFoundException("Image not found.");
        if (image.ListingId != listingId)
            throw new NotFoundException("Image not found for listing.");

        await _unitOfWork.BeginAsync(cancellationToken);
        try
        {
            await _imageRepository.SetCoverAsync(listingId, imageId, cancellationToken);
            await _unitOfWork.CommitAsync(cancellationToken);
        }
        catch
        {
            await _unitOfWork.RollbackAsync(cancellationToken);
            throw;
        }

        var images = await _imageRepository.GetByListingIdAsync(listingId, cancellationToken);
        return images
            .Select(i => new ListingImageDto(i.ImageId, i.ListingId, i.ImageUrl, i.DisplayOrder, i.IsCover))
            .ToList();
    }

    public async Task<OwnerListingSummaryDto> GetMySummaryAsync(CancellationToken cancellationToken = default)
    {
        var ownerId = _currentUser.GetRequiredUserId();
        var stats = await _listingRepository.GetOwnerStatsAsync(ownerId, cancellationToken);
        return new OwnerListingSummaryDto(stats.TotalListings, stats.ActiveListings, stats.InactiveListings, stats.DraftListings);
    }

    private async Task<BookListing> GetOwnedListingAsync(Guid listingId, CancellationToken cancellationToken)
    {
        var listing = await _listingRepository.GetByIdAsync(listingId, cancellationToken)
                      ?? throw new NotFoundException("Listing not found.");
        if (listing.OwnerId != _currentUser.GetRequiredUserId())
            throw new ForbiddenException("Only the listing owner can modify this listing.");
        return listing;
    }

    private async Task ValidateListingDataAsync(
        Guid bookId,
        Guid? pickupAddressId,
        string condition,
        string rentalFrequency,
        decimal bookCost,
        decimal rentalAmount,
        decimal depositAmount,
        int totalQuantity,
        int availableQuantity,
        Guid ownerId,
        CancellationToken cancellationToken)
    {
        _ = await _bookRepository.GetByIdAsync(bookId, cancellationToken)
            ?? throw new NotFoundException("Book not found.");

        if (!BookCondition.IsValid(condition))
            throw new ValidationException("Invalid book condition.");
        if (!RentalFrequency.IsValid(rentalFrequency))
            throw new ValidationException("Invalid rental frequency.");
        if (bookCost < 0)
            throw new ValidationException("Book cost cannot be negative.");
        if (rentalAmount <= 0)
            throw new ValidationException("Rental amount must be greater than zero.");
        if (depositAmount < 0)
            throw new ValidationException("Deposit amount cannot be negative.");
        if (totalQuantity <= 0)
            throw new ValidationException("Quantity must be greater than zero.");
        if (availableQuantity < 0 || availableQuantity > totalQuantity)
            throw new ValidationException("Available quantity cannot exceed total quantity or be negative.");

        if (pickupAddressId.HasValue)
        {
            var address = await _addressRepository.GetByIdAsync(pickupAddressId.Value, cancellationToken)
                          ?? throw new NotFoundException("Pickup address not found.");
            if (address.UserId != ownerId)
                throw new ForbiddenException("Pickup address must belong to the listing owner.");
        }
    }

    private static void EnsureCanActivate(Guid bookId, decimal rentalAmount, int totalQuantity, string condition, string rentalFrequency)
    {
        if (bookId == Guid.Empty || rentalAmount <= 0 || totalQuantity <= 0 ||
            !BookCondition.IsValid(condition) || !RentalFrequency.IsValid(rentalFrequency))
        {
            throw new ValidationException("Listing cannot be activated without valid required information.");
        }
    }

    private async Task<ListingDto> ToDtoAsync(BookListing listing, CancellationToken cancellationToken)
    {
        var images = await _imageRepository.GetByListingIdAsync(listing.ListingId, cancellationToken);
        return new ListingDto(
            listing.ListingId,
            listing.BookId,
            listing.OwnerId,
            listing.PickupAddressId,
            listing.Condition,
            listing.BookCost,
            listing.RentalAmount,
            listing.RentalFrequency,
            listing.DepositAmount,
            listing.TotalQuantity,
            listing.AvailableQuantity,
            listing.Status,
            listing.CreatedAt,
            listing.UpdatedAt,
            images.Select(i => new ListingImageDto(i.ImageId, i.ListingId, i.ImageUrl, i.DisplayOrder, i.IsCover)).ToList());
    }
}
