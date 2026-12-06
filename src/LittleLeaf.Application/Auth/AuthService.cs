using LittleLeaf.Application.Abstractions.Auth;
using LittleLeaf.Application.Abstractions.Persistence;
using LittleLeaf.Domain.Entities;
using LittleLeaf.Domain.Enums;
using LittleLeaf.Domain.Exceptions;
using Microsoft.Extensions.Options;

namespace LittleLeaf.Application.Auth;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";
    public string Issuer { get; set; } = "LittleLeaf";
    public string Audience { get; set; } = "LittleLeaf";
    public string Key { get; set; } = "CHANGE_ME_TO_A_LONG_RANDOM_SECRET_KEY_32+";
    public int ExpiryMinutes { get; set; } = 10080;
}

public interface IAuthService
{
    Task<AuthResponse> AuthenticateWithGoogleAsync(GoogleAuthRequest request, CancellationToken cancellationToken = default);
}

public sealed class AuthService : IAuthService
{
    private readonly IGoogleTokenValidator _googleTokenValidator;
    private readonly IUserRepository _userRepository;
    private readonly IJwtTokenService _jwtTokenService;
    private readonly JwtOptions _jwtOptions;

    public AuthService(
        IGoogleTokenValidator googleTokenValidator,
        IUserRepository userRepository,
        IJwtTokenService jwtTokenService,
        IOptions<JwtOptions> jwtOptions)
    {
        _googleTokenValidator = googleTokenValidator;
        _userRepository = userRepository;
        _jwtTokenService = jwtTokenService;
        _jwtOptions = jwtOptions.Value;
    }

    public async Task<AuthResponse> AuthenticateWithGoogleAsync(GoogleAuthRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.IdToken))
            throw new ValidationException("Google ID token is required.");

        var identity = await _googleTokenValidator.ValidateAsync(request.IdToken, cancellationToken);
        if (!identity.EmailVerified)
            throw new UnauthorizedException("Google email is not verified.");

        var user = await _userRepository.GetByGoogleSubjectAsync(identity.Subject, cancellationToken)
                   ?? await _userRepository.GetByEmailAsync(identity.Email, cancellationToken);

        if (user is null)
        {
            user = new User
            {
                UserId = Guid.NewGuid(),
                FirstName = string.IsNullOrWhiteSpace(identity.GivenName) ? identity.Email.Split('@')[0] : identity.GivenName!,
                LastName = identity.FamilyName,
                Email = identity.Email,
                GoogleSubject = identity.Subject,
                ProfileImageUrl = identity.PictureUrl,
                Role = UserRole.User,
                AccountStatus = AccountStatus.Active,
                CreatedAt = DateTimeOffset.UtcNow,
                UpdatedAt = DateTimeOffset.UtcNow
            };
            user = await _userRepository.InsertAsync(user, cancellationToken);
        }
        else
        {
            user.GoogleSubject ??= identity.Subject;
            user.ProfileImageUrl = identity.PictureUrl ?? user.ProfileImageUrl;
            if (!string.IsNullOrWhiteSpace(identity.GivenName))
                user.FirstName = identity.GivenName!;
            if (!string.IsNullOrWhiteSpace(identity.FamilyName))
                user.LastName = identity.FamilyName;
            user.UpdatedAt = DateTimeOffset.UtcNow;
            await _userRepository.UpdateAsync(user, cancellationToken);
        }

        if (!string.Equals(user.AccountStatus, AccountStatus.Active, StringComparison.OrdinalIgnoreCase))
            throw new ForbiddenException("Account is not active.");

        var token = _jwtTokenService.CreateToken(user);
        return new AuthResponse(
            token,
            DateTimeOffset.UtcNow.AddMinutes(_jwtOptions.ExpiryMinutes),
            UserMappings.ToDto(user));
    }
}

public static class UserMappings
{
    public static UserDto ToDto(User user) => new(
        user.UserId,
        user.FirstName,
        user.LastName,
        user.Email,
        user.MobileNumber,
        user.ProfileImageUrl,
        user.Role,
        user.AccountStatus,
        user.CreatedAt,
        user.UpdatedAt);

    public static AddressDto ToDto(UserAddress address) => new(
        address.AddressId,
        address.UserId,
        address.AddressLine1,
        address.AddressLine2,
        address.City,
        address.State,
        address.Country,
        address.PostalCode,
        address.Latitude,
        address.Longitude,
        address.IsDefault,
        address.CreatedAt,
        address.UpdatedAt);
}
