using LittleLeaf.Application.Abstractions.Persistence;
using LittleLeaf.Application.Auth;
using LittleLeaf.Application.Common;
using LittleLeaf.Domain.Entities;
using LittleLeaf.Domain.Exceptions;

namespace LittleLeaf.Application.Users;

public interface IUserService
{
    Task<UserDto> GetMeAsync(CancellationToken cancellationToken = default);
    Task<UserDto> UpdateMeAsync(UpdateUserRequest request, CancellationToken cancellationToken = default);
    Task<UserDto> GetByIdAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AddressDto>> GetMyAddressesAsync(CancellationToken cancellationToken = default);
    Task<AddressDto> AddAddressAsync(UpsertAddressRequest request, CancellationToken cancellationToken = default);
    Task<AddressDto> UpdateAddressAsync(Guid addressId, UpsertAddressRequest request, CancellationToken cancellationToken = default);
    Task DeleteAddressAsync(Guid addressId, CancellationToken cancellationToken = default);
}

public sealed class UserService : IUserService
{
    private readonly IUserRepository _userRepository;
    private readonly IUserAddressRepository _addressRepository;
    private readonly ICommunityRepository _communityRepository;
    private readonly ICurrentUserService _currentUser;

    public UserService(
        IUserRepository userRepository,
        IUserAddressRepository addressRepository,
        ICommunityRepository communityRepository,
        ICurrentUserService currentUser)
    {
        _userRepository = userRepository;
        _addressRepository = addressRepository;
        _communityRepository = communityRepository;
        _currentUser = currentUser;
    }

    public async Task<UserDto> GetMeAsync(CancellationToken cancellationToken = default)
    {
        var user = await GetRequiredCurrentUserAsync(cancellationToken);
        return UserMappings.ToDto(user);
    }

    public async Task<UserDto> UpdateMeAsync(UpdateUserRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.FirstName))
            throw new ValidationException("First name is required.");

        var user = await GetRequiredCurrentUserAsync(cancellationToken);

        // Email and role are strictly read-only here.
        user.FirstName = request.FirstName.Trim();
        user.LastName = string.IsNullOrWhiteSpace(request.LastName) ? null : request.LastName.Trim();
        user.MobileNumber = string.IsNullOrWhiteSpace(request.MobileNumber) ? null : request.MobileNumber.Trim();
        user.WhatsappNotificationsEnabled = request.WhatsappNotificationsEnabled;

        if (request.CommunityId.HasValue)
        {
            var community = await _communityRepository.GetByIdAsync(request.CommunityId.Value, cancellationToken);
            if (community is null || !community.IsActive)
                throw new ValidationException("Community not found or inactive.");
            user.CommunityId = request.CommunityId;
        }
        else
        {
            user.CommunityId = null;
        }

        if (request.ProfileImageUrl is not null)
            user.ProfileImageUrl = string.IsNullOrWhiteSpace(request.ProfileImageUrl)
                ? null
                : request.ProfileImageUrl.Trim();

        user.UpdatedAt = DateTimeOffset.UtcNow;
        await _userRepository.UpdateAsync(user, cancellationToken);
        return UserMappings.ToDto(user);
    }

    public async Task<UserDto> GetByIdAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var user = await _userRepository.GetByIdAsync(userId, cancellationToken)
                   ?? throw new NotFoundException("User not found.");
        return UserMappings.ToDto(user);
    }

    public async Task<IReadOnlyList<AddressDto>> GetMyAddressesAsync(CancellationToken cancellationToken = default)
    {
        var userId = _currentUser.GetRequiredUserId();
        var addresses = await _addressRepository.GetByUserIdAsync(userId, cancellationToken);
        return addresses.Select(UserMappings.ToDto).ToList();
    }

    public async Task<AddressDto> AddAddressAsync(UpsertAddressRequest request, CancellationToken cancellationToken = default)
    {
        ValidateAddress(request);
        var userId = _currentUser.GetRequiredUserId();

        if (request.IsDefault)
            await _addressRepository.ClearDefaultAsync(userId, cancellationToken);

        var address = new UserAddress
        {
            AddressId = Guid.NewGuid(),
            UserId = userId,
            AddressLine1 = request.AddressLine1.Trim(),
            AddressLine2 = request.AddressLine2?.Trim(),
            City = request.City.Trim(),
            State = request.State?.Trim(),
            Country = request.Country.Trim(),
            PostalCode = request.PostalCode?.Trim(),
            Latitude = request.Latitude,
            Longitude = request.Longitude,
            IsDefault = request.IsDefault,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };

        address = await _addressRepository.InsertAsync(address, cancellationToken);
        return UserMappings.ToDto(address);
    }

    public async Task<AddressDto> UpdateAddressAsync(Guid addressId, UpsertAddressRequest request, CancellationToken cancellationToken = default)
    {
        ValidateAddress(request);
        var userId = _currentUser.GetRequiredUserId();
        var address = await _addressRepository.GetByIdAsync(addressId, cancellationToken)
                      ?? throw new NotFoundException("Address not found.");

        if (address.UserId != userId)
            throw new ForbiddenException("You can only update your own addresses.");

        if (request.IsDefault)
            await _addressRepository.ClearDefaultAsync(userId, cancellationToken);

        address.AddressLine1 = request.AddressLine1.Trim();
        address.AddressLine2 = request.AddressLine2?.Trim();
        address.City = request.City.Trim();
        address.State = request.State?.Trim();
        address.Country = request.Country.Trim();
        address.PostalCode = request.PostalCode?.Trim();
        address.Latitude = request.Latitude;
        address.Longitude = request.Longitude;
        address.IsDefault = request.IsDefault;
        address.UpdatedAt = DateTimeOffset.UtcNow;

        await _addressRepository.UpdateAsync(address, cancellationToken);
        return UserMappings.ToDto(address);
    }

    public async Task DeleteAddressAsync(Guid addressId, CancellationToken cancellationToken = default)
    {
        var userId = _currentUser.GetRequiredUserId();
        var address = await _addressRepository.GetByIdAsync(addressId, cancellationToken)
                      ?? throw new NotFoundException("Address not found.");

        if (address.UserId != userId)
            throw new ForbiddenException("You can only delete your own addresses.");

        await _addressRepository.DeleteAsync(addressId, cancellationToken);
    }

    private async Task<User> GetRequiredCurrentUserAsync(CancellationToken cancellationToken)
    {
        var userId = _currentUser.GetRequiredUserId();
        return await _userRepository.GetByIdAsync(userId, cancellationToken)
               ?? throw new NotFoundException("User not found.");
    }

    private static void ValidateAddress(UpsertAddressRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.AddressLine1))
            throw new ValidationException("Address line 1 is required.");
        if (string.IsNullOrWhiteSpace(request.City))
            throw new ValidationException("City is required.");
        if (string.IsNullOrWhiteSpace(request.Country))
            throw new ValidationException("Country is required.");
        if (request.Latitude is < -90 or > 90)
            throw new ValidationException("Latitude must be between -90 and 90.");
        if (request.Longitude is < -180 or > 180)
            throw new ValidationException("Longitude must be between -180 and 180.");
    }
}
