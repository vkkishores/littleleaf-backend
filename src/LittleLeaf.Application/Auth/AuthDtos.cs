namespace LittleLeaf.Application.Auth;

public sealed record GoogleAuthRequest(string IdToken);

public sealed record AuthResponse(
    string AccessToken,
    DateTimeOffset ExpiresAt,
    UserDto User);

public sealed record UserDto(
    Guid UserId,
    string FirstName,
    string? LastName,
    string Email,
    string? MobileNumber,
    string? ProfileImageUrl,
    Guid? CommunityId,
    string Role,
    bool IsAdmin,
    string AccountStatus,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

/// <summary>
/// Profile completion fields only. Name/email/picture come from Google login and are ignored here.
/// </summary>
public sealed record UpdateUserRequest(
    string? MobileNumber,
    Guid? CommunityId,
    string? FirstName = null,
    string? LastName = null,
    string? ProfileImageUrl = null);

public sealed record AddressDto(
    Guid AddressId,
    Guid UserId,
    string AddressLine1,
    string? AddressLine2,
    string City,
    string? State,
    string Country,
    string? PostalCode,
    decimal? Latitude,
    decimal? Longitude,
    bool IsDefault,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

public sealed record UpsertAddressRequest(
    string AddressLine1,
    string? AddressLine2,
    string City,
    string? State,
    string Country,
    string? PostalCode,
    decimal? Latitude,
    decimal? Longitude,
    bool IsDefault);
