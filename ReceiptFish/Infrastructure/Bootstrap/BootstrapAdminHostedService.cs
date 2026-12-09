using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using ReceiptFish.Web.Infrastructure.Identity;
using ReceiptFish.Web.Infrastructure.Persistence;
using ReceiptFish.Web.Infrastructure.Persistence.Entities;
using ReceiptFish.Web.Infrastructure.Persistence.Enums;

namespace ReceiptFish.Web.Infrastructure.Bootstrap;

public sealed class BootstrapAdminHostedService(
    IServiceProvider serviceProvider,
    IOptions<BootstrapAdminOptions> options,
    ILogger<BootstrapAdminHostedService> logger) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        var bootstrap = options.Value;

        if (!bootstrap.Enabled)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(bootstrap.Email)
            || string.IsNullOrWhiteSpace(bootstrap.Password)
            || string.IsNullOrWhiteSpace(bootstrap.DisplayName)
            || string.IsNullOrWhiteSpace(bootstrap.FirmName))
        {
            logger.LogWarning("BootstrapAdmin is enabled but required values are missing.");
            return;
        }

        using var scope = serviceProvider.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        var hasAccountant = await dbContext.Users
            .AnyAsync(x => x.RoleType == RoleType.Accountant, cancellationToken);

        if (hasAccountant)
        {
            logger.LogInformation("BootstrapAdmin skipped because an accountant user already exists.");
            return;
        }

        var existingUser = await userManager.FindByEmailAsync(bootstrap.Email);
        if (existingUser is not null)
        {
            logger.LogInformation("BootstrapAdmin skipped because the configured email already exists.");
            return;
        }

        var now = DateTimeOffset.UtcNow;

        await using var tx = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        var account = new Account
        {
            Name = string.IsNullOrWhiteSpace(bootstrap.AccountName) ? bootstrap.DisplayName : bootstrap.AccountName,
            FirmName = bootstrap.FirmName,
            SubscriptionStatus = "Active",
            CreatedUtc = now,
            UpdatedUtc = now
        };

        dbContext.Accounts.Add(account);
        await dbContext.SaveChangesAsync(cancellationToken);

        var company = new Company
        {
            AccountId = account.AccountId,
            Name = string.IsNullOrWhiteSpace(bootstrap.InitialCompanyName) ? bootstrap.FirmName : bootstrap.InitialCompanyName,
            IsActive = true,
            CreatedUtc = now,
            UpdatedUtc = now
        };

        dbContext.Companies.Add(company);
        await dbContext.SaveChangesAsync(cancellationToken);

        var user = new ApplicationUser
        {
            UserName = bootstrap.Email,
            Email = bootstrap.Email,
            EmailConfirmed = true,
            AccountId = account.AccountId,
            RoleType = RoleType.Accountant,
            DisplayName = bootstrap.DisplayName,
            IsActive = true,
            CreatedUtc = now,
            UpdatedUtc = now
        };

        var createResult = await userManager.CreateAsync(user, bootstrap.Password);
        if (!createResult.Succeeded)
        {
            var errors = string.Join("; ", createResult.Errors.Select(x => x.Description));
            throw new InvalidOperationException($"Failed to create bootstrap administrator: {errors}");
        }

        dbContext.UserPermissionScopes.Add(new UserPermissionScope
        {
            AccountId = account.AccountId,
            UserId = user.Id,
            ScopeType = PermissionScopeType.Company,
            ScopeCompanyId = company.CompanyId,
            ScopeClientUserId = null,
            IsAdministrator = true,
            CanRead = true,
            CanWrite = true,
            CanDelete = true,
            CreatedUtc = now
        });

        await dbContext.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);

        logger.LogInformation("BootstrapAdmin completed and seeded initial accountant administrator for account {AccountId}.", account.AccountId);
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
