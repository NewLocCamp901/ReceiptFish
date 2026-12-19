using Microsoft.EntityFrameworkCore;
using ReceiptFish.Web.Infrastructure.Identity;
using ReceiptFish.Web.Infrastructure.Persistence.Entities;

namespace ReceiptFish.Web.Application.Abstractions;

public interface IApplicationDbContext
{
    DbSet<Account> Accounts { get; }
    DbSet<Company> Companies { get; }
    DbSet<ApplicationUser> Users { get; }
    DbSet<ClientCompanyMembership> ClientCompanyMemberships { get; }
    DbSet<UserPermissionScope> UserPermissionScopes { get; }
    DbSet<RegistrationDraft> RegistrationDrafts { get; }
    DbSet<SubscriptionCheckoutAttempt> SubscriptionCheckoutAttempts { get; }
    DbSet<UploadIntent> UploadIntents { get; }
    DbSet<Image> Images { get; }
    DbSet<UploadPointsMonthly> UploadPointsMonthlies { get; }
    DbSet<ImageAccessRule> ImageAccessRules { get; }
    DbSet<ImageRevision> ImageRevisions { get; }
    DbSet<InboundEmailMessage> InboundEmailMessages { get; }
    DbSet<InboundSmsMessage> InboundSmsMessages { get; }
    DbSet<InboundEmailAttachment> InboundEmailAttachments { get; }
    DbSet<InboundSmsAttachment> InboundSmsAttachments { get; }
    DbSet<RegisteredSenderMapping> RegisteredSenderMappings { get; }
    DbSet<AccountantClientAccess> AccountantClientAccesses { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
