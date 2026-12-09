using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ReceiptFish.Web.Infrastructure.Bootstrap;
using ReceiptFish.Web.Application.Abstractions;
using ReceiptFish.Web.Infrastructure.Identity;
using ReceiptFish.Web.Infrastructure.Persistence;
using ReceiptFish.Web.Infrastructure.Storage;
using ReceiptFish.Web.Application.Uploads;

namespace ReceiptFish.Web.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Connection string 'DefaultConnection' was not found.");

        services.AddDbContext<AppDbContext>(options =>
            options.UseSqlServer(connectionString));

        services.AddScoped<IApplicationDbContext>(provider => provider.GetRequiredService<AppDbContext>());

        services
            .AddIdentityCore<ApplicationUser>(options =>
            {
                options.User.RequireUniqueEmail = true;
            })
            .AddEntityFrameworkStores<AppDbContext>()
            .AddSignInManager()
            .AddDefaultTokenProviders();

        services
            .AddAuthentication(IdentityConstants.ApplicationScheme)
            .AddIdentityCookies();

        services.AddScoped<IUserClaimsPrincipalFactory<ApplicationUser>, ApplicationUserClaimsPrincipalFactory>();

        services.AddAuthorization(options =>
        {
            options.AddPolicy(AuthPolicies.AccountantOnly, policy =>
                policy.RequireAuthenticatedUser().RequireRole("Accountant"));
            options.AddPolicy(AuthPolicies.ClientOnly, policy =>
                policy.RequireAuthenticatedUser().RequireRole("Client"));
            options.AddPolicy(AuthPolicies.Management, policy =>
                policy.RequireAuthenticatedUser().RequireRole("Accountant"));
        });

        services
            .AddOptions<BootstrapAdminOptions>()
            .Bind(configuration.GetSection(BootstrapAdminOptions.SectionName));

        services.AddHostedService<BootstrapAdminHostedService>();
        services.AddScoped<IFileStorageService, LocalFileStorageService>();

        return services;
    }
}
