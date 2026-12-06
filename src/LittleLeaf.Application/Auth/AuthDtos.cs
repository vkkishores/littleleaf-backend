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
    string Role,
    string AccountStatus,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

public sealed record UpdateUserRequest(
    string FirstName,
    string? LastName,
    string? MobileNumber,
    string? ProfileImageUrl);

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
