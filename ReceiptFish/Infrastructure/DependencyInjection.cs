using Amazon.S3;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using ReceiptFish.Web.Infrastructure.Bootstrap;
using ReceiptFish.Web.Application.Abstractions;
using ReceiptFish.Web.Infrastructure.Identity;
using ReceiptFish.Web.Infrastructure.Persistence;
using ReceiptFish.Web.Infrastructure.Storage;
using ReceiptFish.Web.Application.Uploads;
using ReceiptFish.Web.Application.Providers;
using ReceiptFish.Web.Infrastructure.Providers;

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

        services.ConfigureApplicationCookie(options =>
        {
            options.LoginPath = "/login";
            options.AccessDeniedPath = "/login";
        });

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

        services
            .AddOptions<BackblazeStorageOptions>()
            .Bind(configuration.GetSection(BackblazeStorageOptions.SectionName));
        services.AddSingleton<IAmazonS3>(provider => BackblazeClientFactory.Create(
            provider.GetRequiredService<IOptions<BackblazeStorageOptions>>()));
        services.AddSingleton<BackblazeFileStorageService>();
        services.AddSingleton<IVerifiedFileStorageService>(provider => provider.GetRequiredService<BackblazeFileStorageService>());
        services
            .AddOptions<StripeProviderOptions>()
            .Bind(configuration.GetSection(StripeProviderOptions.SectionName));
        services
            .AddOptions<TwilioProviderOptions>()
            .Bind(configuration.GetSection(TwilioProviderOptions.SectionName));

        services.AddSingleton<IStripeCheckoutProvider, DisabledStripeCheckoutProvider>();
        services.AddSingleton<ITwilioSmsProvider, DisabledTwilioSmsProvider>();

        return services;
    }
}
