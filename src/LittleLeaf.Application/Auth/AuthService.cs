using LittleLeaf.Application.Abstractions.Auth;
using LittleLeaf.Application.Abstractions.Email;
using LittleLeaf.Application.Abstractions.Persistence;
using LittleLeaf.Application.Email;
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
    private readonly IEmailService _emailService;
    private readonly IJwtTokenService _jwtTokenService;
    private readonly JwtOptions _jwtOptions;

    public AuthService(
        IGoogleTokenValidator googleTokenValidator,
        IUserRepository userRepository,
        IEmailService emailService,
        IJwtTokenService jwtTokenService,
        IOptions<JwtOptions> jwtOptions)
    {
        _googleTokenValidator = googleTokenValidator;
        _userRepository = userRepository;
        _emailService = emailService;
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
            var (firstName, lastName) = ResolveName(identity);
            user = new User
            {
                UserId = Guid.NewGuid(),
                FirstName = firstName,
                LastName = lastName,
                Email = identity.Email.Trim(),
                MobileNumber = null,
                CommunityId = null,
                WhatsappNotificationsEnabled = false,
                GoogleSubject = identity.Subject,
                ProfileImageUrl = identity.PictureUrl,
                Role = UserRole.User,
                AccountStatus = AccountStatus.Active,
                CreatedAt = DateTimeOffset.UtcNow,
                UpdatedAt = DateTimeOffset.UtcNow
            };
            user = await _userRepository.InsertAsync(user, cancellationToken);

            // First login only: the user row was just inserted. Never fails login.
            await SendWelcomeEmailAsync(user, cancellationToken);
        }
        // Existing user: do NOT overwrite name, email, or profile fields on login.
        // Admin or user profile updates remain the source of truth.

        if (!string.Equals(user.AccountStatus, AccountStatus.Active, StringComparison.OrdinalIgnoreCase))
            throw new ForbiddenException("Account is not active.");

        var token = _jwtTokenService.CreateToken(user);
        return new AuthResponse(
            token,
            DateTimeOffset.UtcNow.AddMinutes(_jwtOptions.ExpiryMinutes),
            UserMappings.ToDto(user));
    }

    private async Task SendWelcomeEmailAsync(User user, CancellationToken cancellationToken)
    {
        var fullName = string.IsNullOrWhiteSpace(user.LastName)
            ? user.FirstName
            : $"{user.FirstName} {user.LastName}";

        var values = new Dictionary<string, string?>(StringComparer.Ordinal)
        {
            ["AppName"] = "LittleLeaf",
            ["FirstName"] = user.FirstName,
            ["FullName"] = fullName
        };

        await _emailService.SendTemplateAsync(EmailTemplateKeys.WelcomeUser, user.Email, null, values, cancellationToken);
    }

    private static (string FirstName, string? LastName) ResolveName(GoogleIdentity identity)
    {
        if (!string.IsNullOrWhiteSpace(identity.GivenName))
        {
            var last = string.IsNullOrWhiteSpace(identity.FamilyName) ? null : identity.FamilyName.Trim();
            return (identity.GivenName.Trim(), last);
        }

        if (!string.IsNullOrWhiteSpace(identity.FullName))
        {
            var parts = identity.FullName.Trim().Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length > 0)
                return (parts[0], parts.Length > 1 ? parts[1].Trim() : null);
        }

        var local = identity.Email.Split('@')[0];
        return (string.IsNullOrWhiteSpace(local) ? "User" : local, null);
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
        user.CommunityId,
        user.WhatsappNotificationsEnabled,
        user.Role,
        string.Equals(user.Role, UserRole.Admin, StringComparison.OrdinalIgnoreCase),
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
