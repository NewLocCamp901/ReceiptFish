using Microsoft.EntityFrameworkCore;
using ReceiptFish.Web.Application.IntakeStatus;
using ReceiptFish.Web.Infrastructure.Identity;
using ReceiptFish.Web.Infrastructure.Persistence;
using ReceiptFish.Web.Infrastructure.Persistence.Entities;
using ReceiptFish.Web.Infrastructure.Persistence.Enums;
using Xunit;

namespace ReceiptFish.Tests;

public sealed class IntakeStatusServiceTests
{
    [Fact]
    public async Task GetFeedAsync_FiltersToClientMembershipCompanies()
    {
        await using var context = CreateContext();
        var accountId = await CreateAccountAsync(context, "intake-client");
        var companyA = await CreateCompanyAsync(context, accountId, "Company A");
        var companyB = await CreateCompanyAsync(context, accountId, "Company B");
        var client = await CreateUserAsync(context, accountId, "intake-client", RoleType.Client);

        context.ClientCompanyMemberships.Add(new ClientCompanyMembership
        {
            AccountId = accountId,
            CompanyId = companyA,
            ClientUserId = client.Id,
            CreatedUtc = DateTimeOffset.UtcNow
        });

        context.InboundEmailMessages.Add(new InboundEmailMessage
        {
            AccountId = accountId,
            ResolvedCompanyId = companyA,
            ResolvedClientUserId = client.Id,
            SenderEmail = "a@sender.local",
            Subject = "A",
            BodyText = "Body A",
            ProcessingStatus = "Processed",
            ReceivedUtc = DateTimeOffset.UtcNow.AddMinutes(-20),
            ProcessedUtc = DateTimeOffset.UtcNow.AddMinutes(-19)
        });

        context.InboundSmsMessages.Add(new InboundSmsMessage
        {
            AccountId = accountId,
            ResolvedCompanyId = companyB,
            ResolvedClientUserId = client.Id,
            SenderPhoneNumber = "+15550001111",
            MessageBody = "B",
            MediaCount = 1,
            ProcessingStatus = "Processed",
            ReceivedUtc = DateTimeOffset.UtcNow.AddMinutes(-10),
            ProcessedUtc = DateTimeOffset.UtcNow.AddMinutes(-9)
        });

        await context.SaveChangesAsync();

        var service = new IntakeStatusService(context);

        var feed = await service.GetFeedAsync(new IntakeStatusFeedRequest(accountId, client.Id, null, 50));

        Assert.Single(feed);
        Assert.Equal(companyA, feed[0].CompanyId);
        Assert.Equal("Email", feed[0].Channel);
    }

    [Fact]
    public async Task GetFeedAsync_Throws_WhenCompanyFilterNotReadable()
    {
        await using var context = CreateContext();
        var accountId = await CreateAccountAsync(context, "intake-forbidden");
        var companyA = await CreateCompanyAsync(context, accountId, "Readable");
        var companyB = await CreateCompanyAsync(context, accountId, "NotReadable");
        var accountant = await CreateUserAsync(context, accountId, "intake-forbidden", RoleType.Accountant);
        await AddCompanyScopeAsync(context, accountId, accountant.Id, companyA, canRead: true);

        var service = new IntakeStatusService(context);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.GetFeedAsync(
            new IntakeStatusFeedRequest(accountId, accountant.Id, companyB, 50)));
    }

    [Fact]
    public async Task GetFeedAsync_ReturnsNewestItemsAcrossChannels()
    {
        await using var context = CreateContext();
        var accountId = await CreateAccountAsync(context, "intake-order");
        var company = await CreateCompanyAsync(context, accountId, "Company");
        var accountant = await CreateUserAsync(context, accountId, "intake-order", RoleType.Accountant);
        await AddCompanyScopeAsync(context, accountId, accountant.Id, company, canRead: true);

        context.InboundSmsMessages.Add(new InboundSmsMessage
        {
            AccountId = accountId,
            ResolvedCompanyId = company,
            SenderPhoneNumber = "+15550000001",
            MessageBody = "older",
            MediaCount = 0,
            ProcessingStatus = "Pending",
            ReceivedUtc = DateTimeOffset.UtcNow.AddMinutes(-30)
        });

        context.InboundEmailMessages.Add(new InboundEmailMessage
        {
            AccountId = accountId,
            ResolvedCompanyId = company,
            SenderEmail = "new@sender.local",
            Subject = "new",
            BodyText = "latest",
            ProcessingStatus = "Processed",
            ReceivedUtc = DateTimeOffset.UtcNow.AddMinutes(-5),
            ProcessedUtc = DateTimeOffset.UtcNow.AddMinutes(-4)
        });

        await context.SaveChangesAsync();

        var service = new IntakeStatusService(context);

        var feed = await service.GetFeedAsync(new IntakeStatusFeedRequest(accountId, accountant.Id, null, 10));

        Assert.Equal(2, feed.Count);
        Assert.Equal("Email", feed[0].Channel);
        Assert.Equal("Sms", feed[1].Channel);
    }

    private static async Task<long> CreateAccountAsync(AppDbContext context, string suffix)
    {
        var now = DateTimeOffset.UtcNow;
        var account = new Account
        {
            Name = $"Account-{suffix}",
            FirmName = $"Firm-{suffix}",
            SubscriptionStatus = "Active",
            CreatedUtc = now,
            UpdatedUtc = now
        };

        context.Accounts.Add(account);
        await context.SaveChangesAsync();
        return account.AccountId;
    }

    private static async Task<long> CreateCompanyAsync(AppDbContext context, long accountId, string name)
    {
        var now = DateTimeOffset.UtcNow;
        var company = new Company
        {
            AccountId = accountId,
            Name = name,
            IsActive = true,
            CreatedUtc = now,
            UpdatedUtc = now
        };

        context.Companies.Add(company);
        await context.SaveChangesAsync();
        return company.CompanyId;
    }

    private static async Task<ApplicationUser> CreateUserAsync(AppDbContext context, long accountId, string suffix, RoleType roleType)
    {
        var now = DateTimeOffset.UtcNow;
        var user = new ApplicationUser
        {
            AccountId = accountId,
            RoleType = roleType,
            DisplayName = $"User {suffix}",
            Email = $"{suffix}@receiptfish.local",
            UserName = $"{suffix}@receiptfish.local",
            IsActive = true,
            CreatedUtc = now,
            UpdatedUtc = now
        };

        context.Users.Add(user);
        await context.SaveChangesAsync();
        return user;
    }

    private static async Task AddCompanyScopeAsync(AppDbContext context, long accountId, string userId, long companyId, bool canRead)
    {
        context.UserPermissionScopes.Add(new UserPermissionScope
        {
            AccountId = accountId,
            UserId = userId,
            ScopeType = PermissionScopeType.Company,
            ScopeCompanyId = companyId,
            ScopeClientUserId = null,
            IsAdministrator = false,
            CanRead = canRead,
            CanWrite = false,
            CanDelete = false,
            CreatedUtc = DateTimeOffset.UtcNow
        });

        await context.SaveChangesAsync();
    }

    private static AppDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase($"intake-status-service-{Guid.NewGuid():N}")
            .Options;

        return new AppDbContext(options);
    }
}
