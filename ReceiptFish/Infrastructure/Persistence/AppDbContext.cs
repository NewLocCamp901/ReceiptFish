using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using ReceiptFish.Web.Application.Abstractions;
using ReceiptFish.Web.Infrastructure.Identity;
using ReceiptFish.Web.Infrastructure.Persistence.Entities;

namespace ReceiptFish.Web.Infrastructure.Persistence;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options)
    : IdentityDbContext<ApplicationUser>(options), IApplicationDbContext
{
    public DbSet<Account> Accounts => Set<Account>();
    public DbSet<Company> Companies => Set<Company>();
    public new DbSet<ApplicationUser> Users => base.Users;
    public DbSet<ClientCompanyMembership> ClientCompanyMemberships => Set<ClientCompanyMembership>();
    public DbSet<RegistrationDraft> RegistrationDrafts => Set<RegistrationDraft>();
    public DbSet<SubscriptionCheckoutAttempt> SubscriptionCheckoutAttempts => Set<SubscriptionCheckoutAttempt>();
    public DbSet<AccountantClientAccess> AccountantClientAccesses => Set<AccountantClientAccess>();
    public DbSet<UserPermissionScope> UserPermissionScopes => Set<UserPermissionScope>();
    public DbSet<UploadIntent> UploadIntents => Set<UploadIntent>();
    public DbSet<Image> Images => Set<Image>();
    public DbSet<ImageRevision> ImageRevisions => Set<ImageRevision>();
    public DbSet<ImageAccessRule> ImageAccessRules => Set<ImageAccessRule>();
    public DbSet<RegisteredSenderMapping> RegisteredSenderMappings => Set<RegisteredSenderMapping>();
    public DbSet<InboundEmailMessage> InboundEmailMessages => Set<InboundEmailMessage>();
    public DbSet<InboundEmailAttachment> InboundEmailAttachments => Set<InboundEmailAttachment>();
    public DbSet<InboundSmsMessage> InboundSmsMessages => Set<InboundSmsMessage>();
    public DbSet<InboundSmsAttachment> InboundSmsAttachments => Set<InboundSmsAttachment>();
    public DbSet<UploadPointsMonthly> UploadPointsMonthlies => Set<UploadPointsMonthly>();
    public DbSet<Setting> Settings => Set<Setting>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}
