using Google.Apis.Auth;
using LittleLeaf.Application.Abstractions.Auth;
using LittleLeaf.Domain.Exceptions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;

namespace LittleLeaf.Infrastructure.Auth;

public sealed class GoogleTokenValidator : IGoogleTokenValidator
{
    private readonly string _clientId;
    private readonly bool _bypassValidation;
    private readonly IHostEnvironment _environment;

    public GoogleTokenValidator(IConfiguration configuration, IHostEnvironment environment)
    {
        _environment = environment;
        _clientId = configuration["Google:ClientId"] ?? string.Empty;
        _bypassValidation = !environment.IsProduction()
            && string.Equals(configuration["Google:BypassValidation"], "true", StringComparison.OrdinalIgnoreCase);
    }

    public async Task<GoogleIdentity> ValidateAsync(string idToken, CancellationToken cancellationToken = default)
    {
        if (_bypassValidation && !_environment.IsProduction() && idToken.StartsWith("dev:", StringComparison.OrdinalIgnoreCase))
        {
            // Development helper: idToken format "dev:subject:email:First:Last[:pictureUrl]"
            var parts = idToken.Split(':', 6);
            if (parts.Length < 3)
                throw new UnauthorizedException("Invalid development Google token format.");

            return new GoogleIdentity(
                parts[1],
                parts[2],
                parts.Length > 3 ? parts[3] : "Dev",
                parts.Length > 4 ? parts[4] : null,
                parts.Length > 5 ? parts[5] : null,
                true);
        }

        try
        {
            var settings = new GoogleJsonWebSignature.ValidationSettings();
            if (!string.IsNullOrWhiteSpace(_clientId))
                settings.Audience = new[] { _clientId };

            var payload = await GoogleJsonWebSignature.ValidateAsync(idToken, settings);
            return new GoogleIdentity(
                payload.Subject,
                payload.Email,
                payload.GivenName,
                payload.FamilyName,
                payload.Picture,
                payload.EmailVerified);
        }
        catch (Exception ex)
        {
            throw new UnauthorizedException($"Invalid Google ID token: {ex.Message}");
        }
    }
}
