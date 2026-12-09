using System.Security.Claims;
using System.Text;
using LittleLeaf.Application.Abstractions.Auth;
using LittleLeaf.Application.Abstractions.Persistence;
using LittleLeaf.Application.Abstractions.Storage;
using LittleLeaf.Application.Auth;
using LittleLeaf.Application.Common;
using LittleLeaf.Infrastructure.Auth;
using LittleLeaf.Infrastructure.Persistence;
using LittleLeaf.Infrastructure.Persistence.Repositories;
using LittleLeaf.Infrastructure.Storage;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.IdentityModel.Tokens;

namespace LittleLeaf.Infrastructure;

public static class DependencyInjection
{
    private static readonly string[] InsecureDefaultKeys =
    {
        "CHANGE_ME_TO_A_LONG_RANDOM_SECRET_KEY_32+",
        "LittleLeaf_Dev_Secret_Key_Change_In_Production_32chars+"
    };

    private static readonly string[] InsecureDefaultServiceKeys =
    {
        "LittleLeaf_Dev_Service_Key_Change_In_Production_32+"
    };

    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment? environment = null)
    {
        DapperTypeHandlers.Register();
        services.Configure<JwtOptions>(configuration.GetSection(JwtOptions.SectionName));

        services.AddScoped<IDbConnectionFactory, DbConnectionFactory>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IUserAddressRepository, UserAddressRepository>();
        services.AddScoped<IBookRepository, BookRepository>();
        services.AddScoped<IListingRepository, ListingRepository>();
        services.AddScoped<IListingImageRepository, ListingImageRepository>();
        services.AddScoped<IGenreRepository, GenreRepository>();
        services.AddScoped<ICommunityRepository, CommunityRepository>();
        services.AddScoped<IRentalRepository, RentalRepository>();
        services.AddScoped<IPaymentRepository, PaymentRepository>();
        services.AddScoped<INotificationRepository, NotificationRepository>();
        services.AddScoped<IGoogleTokenValidator, GoogleTokenValidator>();
        services.AddScoped<IJwtTokenService, JwtTokenService>();
        services.AddSingleton<IFileStorage, LocalFileStorage>();
        services.AddSingleton<DatabaseInitializer>();

        var jwt = configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>() ?? new JwtOptions();
        if (string.IsNullOrWhiteSpace(jwt.Key) || Encoding.UTF8.GetByteCount(jwt.Key) < 32)
            throw new InvalidOperationException("Jwt:Key must be configured and at least 32 bytes long.");

        if (environment?.IsProduction() == true &&
            InsecureDefaultKeys.Contains(jwt.Key, StringComparer.Ordinal))
        {
            throw new InvalidOperationException("Jwt:Key must be overridden with a strong secret in Production.");
        }

        var serviceKey = configuration["Service:ApiKey"] ?? string.Empty;
        if (Encoding.UTF8.GetByteCount(serviceKey) < 32)
            throw new InvalidOperationException("Service:ApiKey must be configured and at least 32 bytes long.");

        if (environment?.IsProduction() == true &&
            InsecureDefaultServiceKeys.Contains(serviceKey, StringComparer.Ordinal))
        {
            throw new InvalidOperationException("Service:ApiKey must be overridden with a strong secret in Production.");
        }

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateIssuerSigningKey = true,
                    ValidateLifetime = true,
                    ValidIssuer = jwt.Issuer,
                    ValidAudience = jwt.Audience,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key)),
                    RoleClaimType = ClaimTypes.Role,
                    NameClaimType = ClaimTypes.NameIdentifier,
                    ClockSkew = TimeSpan.FromMinutes(1)
                };
            });

        services.AddAuthorization(options =>
        {
            options.FallbackPolicy = new AuthorizationPolicyBuilder()
                .RequireAuthenticatedUser()
                .Build();
        });
        return services;
    }
}
