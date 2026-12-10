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
    bool WhatsappNotificationsEnabled,
    string Role,
    bool IsAdmin,
    string AccountStatus,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

public sealed record UpdateUserRequest(
    string FirstName,
    string? LastName,
    string? MobileNumber,
    Guid? CommunityId,
    bool WhatsappNotificationsEnabled = false,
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
