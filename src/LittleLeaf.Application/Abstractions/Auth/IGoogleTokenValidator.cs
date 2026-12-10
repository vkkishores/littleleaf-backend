namespace LittleLeaf.Application.Abstractions.Auth;

public interface IGoogleTokenValidator
{
    Task<GoogleIdentity> ValidateAsync(string idToken, CancellationToken cancellationToken = default);
}

public sealed record GoogleIdentity(
    string Subject,
    string Email,
    string? GivenName,
    string? FamilyName,
    string? PictureUrl,
    bool EmailVerified,
    string? FullName = null);
