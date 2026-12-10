using FluentValidation;
using LittleLeaf.Application.Abstractions.Email;
using LittleLeaf.Application.Auth;
using LittleLeaf.Application.Books;
using LittleLeaf.Application.Email;
using LittleLeaf.Application.Communities;
using LittleLeaf.Application.Dashboards;
using LittleLeaf.Application.Discovery;
using LittleLeaf.Application.Genres;
using LittleLeaf.Application.Listings;
using LittleLeaf.Application.Notifications;
using LittleLeaf.Application.Payments;
using LittleLeaf.Application.Rentals;
using LittleLeaf.Application.Users;
using Microsoft.Extensions.DependencyInjection;

namespace LittleLeaf.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddValidatorsFromAssemblyContaining<AuthService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<IBookService, BookService>();
        services.AddScoped<IListingService, ListingService>();
        services.AddScoped<IDiscoveryService, DiscoveryService>();
        services.AddScoped<IGenreService, GenreService>();
        services.AddScoped<ICommunityService, CommunityService>();
        services.AddScoped<IRentalService, RentalService>();
        services.AddScoped<IRentalEmailNotifier, RentalEmailNotifier>();
        services.AddScoped<IEmailService, EmailService>();
        services.AddScoped<IPaymentService, PaymentService>();
        services.AddScoped<INotificationService, NotificationService>();
        services.AddScoped<IDashboardService, DashboardService>();
        return services;
    }
}
