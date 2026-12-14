using Microsoft.EntityFrameworkCore;
using ReceiptFish.Web.Application.Onboarding;
using ReceiptFish.Web.Infrastructure.Identity;
using ReceiptFish.Web.Infrastructure.Persistence;
using ReceiptFish.Web.Infrastructure.Persistence.Entities;
using ReceiptFish.Web.Infrastructure.Persistence.Enums;
using Xunit;

namespace ReceiptFish.Tests;

public sealed class OnboardingServiceTests
{
    [Fact]
    public async Task CreateRegistrationDraftAsync_PersistsDraft()
    {
        await using var context = CreateContext();
        var service = new OnboardingService(context);

        var request = new CreateRegistrationDraftRequest(
            Email: "registrant@receiptfish.local",
            RegistrantName: "Registrant One",
            FirmName: "Firm One",
            PhoneNumber: "555-0101",
            BillingAddressJson: "{\"line1\":\"100 Main\"}",
            SelectedSubscriptionPlaceholder: "Starter",
            Status: RegistrationDraftStatus.CheckoutPending);

        var draftId = await service.CreateRegistrationDraftAsync(request);

        var persisted = await context.RegistrationDrafts.SingleAsync(x => x.RegistrationDraftId == draftId);

        Assert.Equal("registrant@receiptfish.local", persisted.Email);
        Assert.Equal("Registrant One", persisted.RegistrantName);
        Assert.Equal(RegistrationDraftStatus.CheckoutPending, persisted.Status);
    }

    [Fact]
    public async Task GetRegistrationDraftAsync_ReturnsMappedDraft_WhenFound()
    {
        await using var context = CreateContext();
        var service = new OnboardingService(context);

        var draftId = await service.CreateRegistrationDraftAsync(new CreateRegistrationDraftRequest(
            Email: "draft.get@receiptfish.local",
            RegistrantName: "Draft Getter",
            FirmName: "Draft Firm",
            PhoneNumber: "555-1111",
            BillingAddressJson: "{}",
            SelectedSubscriptionPlaceholder: "Starter",
            Status: RegistrationDraftStatus.Draft));

        var draft = await service.GetRegistrationDraftAsync(draftId);

        Assert.NotNull(draft);
        Assert.Equal(draftId, draft!.RegistrationDraftId);
        Assert.Equal("draft.get@receiptfish.local", draft.Email);
    }

    [Fact]
    public async Task GetRegistrationDraftAsync_ReturnsNull_WhenMissing()
    {
        await using var context = CreateContext();
        var service = new OnboardingService(context);

        var draft = await service.GetRegistrationDraftAsync(123456);

        Assert.Null(draft);
    }

    [Fact]
    public async Task CreateSubscriptionCheckoutAttemptAsync_Throws_WhenDraftMissing()
    {
        await using var context = CreateContext();
        var service = new OnboardingService(context);

        var request = new CreateSubscriptionCheckoutAttemptRequest(
            RegistrationDraftId: 999999,
            PaymentProcessor: "Stripe",
            ProcessorSessionId: "sess_test",
            ProcessorPaymentIntentId: "pi_test",
            Amount: 29.99m,
            Currency: "USD",
            Status: SubscriptionCheckoutAttemptStatus.Initiated,
            FailureReason: null);

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.CreateSubscriptionCheckoutAttemptAsync(request));
    }

    [Fact]
    public async Task CreateSubscriptionCheckoutAttemptAsync_PersistsAttempt_WhenDraftExists()
    {
        await using var context = CreateContext();
        var service = new OnboardingService(context);

        var draftId = await service.CreateRegistrationDraftAsync(new CreateRegistrationDraftRequest(
            Email: "checkout@receiptfish.local",
            RegistrantName: "Checkout User",
            FirmName: "Checkout Firm",
            PhoneNumber: null,
            BillingAddressJson: "{}",
            SelectedSubscriptionPlaceholder: "Pro",
            Status: RegistrationDraftStatus.CheckoutPending));

        var attemptId = await service.CreateSubscriptionCheckoutAttemptAsync(new CreateSubscriptionCheckoutAttemptRequest(
            RegistrationDraftId: draftId,
            PaymentProcessor: "Stripe",
            ProcessorSessionId: "sess_abc",
            ProcessorPaymentIntentId: "pi_abc",
            Amount: 49.00m,
            Currency: "USD",
            Status: SubscriptionCheckoutAttemptStatus.Succeeded,
            FailureReason: null));

        var persisted = await context.SubscriptionCheckoutAttempts.SingleAsync(x => x.SubscriptionCheckoutAttemptId == attemptId);

        Assert.Equal(draftId, persisted.RegistrationDraftId);
        Assert.Equal(SubscriptionCheckoutAttemptStatus.Succeeded, persisted.Status);
        Assert.Equal(49.00m, persisted.Amount);
        Assert.Equal("USD", persisted.Currency);
    }

    [Fact]
    public async Task GetSubscriptionCheckoutAttemptsAsync_ReturnsAttempts_WhenDraftExists()
    {
        await using var context = CreateContext();
        var service = new OnboardingService(context);

        var draftId = await service.CreateRegistrationDraftAsync(new CreateRegistrationDraftRequest(
            Email: "attempts@receiptfish.local",
            RegistrantName: "Attempts User",
            FirmName: "Attempts Firm",
            PhoneNumber: null,
            BillingAddressJson: "{}",
            SelectedSubscriptionPlaceholder: "Pro",
            Status: RegistrationDraftStatus.Draft));

        var now = DateTimeOffset.UtcNow;
        context.SubscriptionCheckoutAttempts.Add(new SubscriptionCheckoutAttempt
        {
            RegistrationDraftId = draftId,
            PaymentProcessor = "Stripe",
            ProcessorSessionId = "sess_old",
            ProcessorPaymentIntentId = "pi_old",
            Amount = 10.00m,
            Currency = "USD",
            Status = SubscriptionCheckoutAttemptStatus.Initiated,
            CreatedUtc = now.AddMinutes(-5),
            UpdatedUtc = now.AddMinutes(-5)
        });

        context.SubscriptionCheckoutAttempts.Add(new SubscriptionCheckoutAttempt
        {
            RegistrationDraftId = draftId,
            PaymentProcessor = "Stripe",
            ProcessorSessionId = "sess_new",
            ProcessorPaymentIntentId = "pi_new",
            Amount = 20.00m,
            Currency = "USD",
            Status = SubscriptionCheckoutAttemptStatus.Succeeded,
            CreatedUtc = now,
            UpdatedUtc = now
        });

        await context.SaveChangesAsync();

        var attempts = await service.GetSubscriptionCheckoutAttemptsAsync(draftId);

        Assert.Equal(2, attempts.Count);
        Assert.Equal("sess_new", attempts[0].ProcessorSessionId);
        Assert.Equal("sess_old", attempts[1].ProcessorSessionId);
    }

    [Fact]
    public async Task GetSubscriptionCheckoutAttemptsAsync_Throws_WhenDraftMissing()
    {
        await using var context = CreateContext();
        var service = new OnboardingService(context);

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.GetSubscriptionCheckoutAttemptsAsync(999999));
    }

    [Fact]
    public async Task MarkRegistrationDraftCheckoutPendingAsync_UpdatesStatus_WhenDraftExists()
    {
        await using var context = CreateContext();
        var service = new OnboardingService(context);

        var draftId = await service.CreateRegistrationDraftAsync(new CreateRegistrationDraftRequest(
            Email: "status@receiptfish.local",
            RegistrantName: "Status User",
            FirmName: "Status Firm",
            PhoneNumber: null,
            BillingAddressJson: "{}",
            SelectedSubscriptionPlaceholder: "Starter",
            Status: RegistrationDraftStatus.Draft));

        var updated = await service.MarkRegistrationDraftCheckoutPendingAsync(draftId);

        var persisted = await context.RegistrationDrafts.SingleAsync(x => x.RegistrationDraftId == draftId);

        Assert.True(updated);
        Assert.Equal(RegistrationDraftStatus.CheckoutPending, persisted.Status);
    }

    [Fact]
    public async Task MarkRegistrationDraftCheckoutPendingAsync_ReturnsFalse_WhenDraftMissing()
    {
        await using var context = CreateContext();
        var service = new OnboardingService(context);

        var updated = await service.MarkRegistrationDraftCheckoutPendingAsync(999999);

        Assert.False(updated);
    }

    [Fact]
    public async Task ProcessCheckoutPaymentResultAsync_Throws_WhenAttemptMissing()
    {
        await using var context = CreateContext();
        var service = new OnboardingService(context);

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.ProcessCheckoutPaymentResultAsync(
            new ProcessCheckoutPaymentResultRequest(
                999999,
                "actor-missing",
                SubscriptionCheckoutAttemptStatus.Succeeded,
                null)));
    }

    [Fact]
    public async Task ProcessCheckoutPaymentResultAsync_ProvisionsArtifacts_WhenSucceeded()
    {
        await using var context = CreateContext();
        var service = new OnboardingService(context);

        var actor = await CreateAccountantActorAsync(context, email: "complete@receiptfish.local", accountId: 10, suffix: "complete-actor");

        var draftId = await service.CreateRegistrationDraftAsync(new CreateRegistrationDraftRequest(
            Email: "complete@receiptfish.local",
            RegistrantName: "Complete User",
            FirmName: "Complete Firm",
            PhoneNumber: "555-0199",
            BillingAddressJson: "{}",
            SelectedSubscriptionPlaceholder: "Pro",
            Status: RegistrationDraftStatus.CheckoutPending));

        var attemptId = await service.CreateSubscriptionCheckoutAttemptAsync(new CreateSubscriptionCheckoutAttemptRequest(
            draftId,
            "Stripe",
            "sess_complete",
            "pi_complete",
            79.00m,
            "USD",
            SubscriptionCheckoutAttemptStatus.Initiated,
            null));

        var result = await service.ProcessCheckoutPaymentResultAsync(new ProcessCheckoutPaymentResultRequest(
            attemptId,
            actor.Id,
            SubscriptionCheckoutAttemptStatus.Succeeded,
            null));

        var persistedDraft = await context.RegistrationDrafts.SingleAsync(x => x.RegistrationDraftId == draftId);
        var account = await context.Accounts.SingleAsync(x => x.AccountId == result.AccountId);
        var user = await context.Users.SingleAsync(x => x.Id == result.AdminUserId);
        var company = await context.Companies.SingleAsync(x => x.CompanyId == result.CompanyId);

        Assert.Equal(SubscriptionCheckoutAttemptStatus.Succeeded, result.CheckoutStatus);
        Assert.Equal(RegistrationDraftStatus.Completed, result.RegistrationDraftStatus);
        Assert.Equal(RegistrationDraftStatus.Completed, persistedDraft.Status);
        Assert.Equal("Complete User", account.Name);
        Assert.Equal(RoleType.Accountant, user.RoleType);
        Assert.Equal("Complete Firm - Primary", company.Name);
        Assert.False(result.IsIdempotentReplay);
    }

    [Fact]
    public async Task ProcessCheckoutPaymentResultAsync_IsIdempotent_OnRepeatSucceeded()
    {
        await using var context = CreateContext();
        var service = new OnboardingService(context);

        context.Accounts.Add(new Account
        {
            AccountId = 20,
            Name = "Idempotent User",
            FirmName = "Idempotent Firm",
            SubscriptionStatus = "Active",
            CreatedUtc = DateTimeOffset.UtcNow,
            UpdatedUtc = DateTimeOffset.UtcNow
        });
        await context.SaveChangesAsync();

        var actor = await CreateAccountantActorAsync(context, email: "idempotent@receiptfish.local", accountId: 20, suffix: "idempotent-actor");

        var draftId = await service.CreateRegistrationDraftAsync(new CreateRegistrationDraftRequest(
            Email: "idempotent@receiptfish.local",
            RegistrantName: "Idempotent User",
            FirmName: "Idempotent Firm",
            PhoneNumber: null,
            BillingAddressJson: "{}",
            SelectedSubscriptionPlaceholder: "Starter",
            Status: RegistrationDraftStatus.CheckoutPending));

        var attemptId = await service.CreateSubscriptionCheckoutAttemptAsync(new CreateSubscriptionCheckoutAttemptRequest(
            draftId,
            "Stripe",
            "sess_idempotent",
            "pi_idempotent",
            19.00m,
            "USD",
            SubscriptionCheckoutAttemptStatus.Initiated,
            null));

        var first = await service.ProcessCheckoutPaymentResultAsync(new ProcessCheckoutPaymentResultRequest(
            attemptId,
            actor.Id,
            SubscriptionCheckoutAttemptStatus.Succeeded,
            null));

        var second = await service.ProcessCheckoutPaymentResultAsync(new ProcessCheckoutPaymentResultRequest(
            attemptId,
            actor.Id,
            SubscriptionCheckoutAttemptStatus.Succeeded,
            null));

        Assert.Equal(first.AccountId, second.AccountId);
        Assert.Equal(first.AdminUserId, second.AdminUserId);
        Assert.Equal(first.CompanyId, second.CompanyId);
        Assert.True(second.IsIdempotentReplay);
        Assert.Equal(1, await context.Accounts.CountAsync());
        Assert.Equal(1, await context.Users.CountAsync(x => x.AccountId == first.AccountId));
        Assert.Equal(1, await context.Companies.CountAsync(x => x.AccountId == first.AccountId));
    }

    [Fact]
    public async Task ProcessCheckoutPaymentResultAsync_UpdatesFailureStatus_WithoutProvisioning()
    {
        await using var context = CreateContext();
        var service = new OnboardingService(context);

        var actor = await CreateAccountantActorAsync(context, email: "failed@receiptfish.local", accountId: 30, suffix: "failed-actor");

        var draftId = await service.CreateRegistrationDraftAsync(new CreateRegistrationDraftRequest(
            Email: "failed@receiptfish.local",
            RegistrantName: "Failed User",
            FirmName: "Failed Firm",
            PhoneNumber: null,
            BillingAddressJson: "{}",
            SelectedSubscriptionPlaceholder: "Starter",
            Status: RegistrationDraftStatus.CheckoutPending));

        var attemptId = await service.CreateSubscriptionCheckoutAttemptAsync(new CreateSubscriptionCheckoutAttemptRequest(
            draftId,
            "Stripe",
            "sess_failed",
            "pi_failed",
            19.00m,
            "USD",
            SubscriptionCheckoutAttemptStatus.Initiated,
            null));

        var result = await service.ProcessCheckoutPaymentResultAsync(new ProcessCheckoutPaymentResultRequest(
            attemptId,
            actor.Id,
            SubscriptionCheckoutAttemptStatus.Failed,
            "Card declined"));

        Assert.Equal(SubscriptionCheckoutAttemptStatus.Failed, result.CheckoutStatus);
        Assert.Equal(RegistrationDraftStatus.CheckoutPending, result.RegistrationDraftStatus);
        Assert.Null(result.AccountId);
        Assert.Null(result.AdminUserId);
        Assert.Null(result.CompanyId);
        Assert.Equal(0, await context.Accounts.CountAsync());
    }

    [Fact]
    public async Task ProcessCheckoutPaymentResultAsync_Throws_WhenActorEmailDoesNotMatchDraft_ForUnprovisionedTenant()
    {
        await using var context = CreateContext();
        var service = new OnboardingService(context);

        var actor = await CreateAccountantActorAsync(context, email: "different@receiptfish.local", accountId: 40, suffix: "mismatch-actor");

        var draftId = await service.CreateRegistrationDraftAsync(new CreateRegistrationDraftRequest(
            Email: "owner@receiptfish.local",
            RegistrantName: "Owner User",
            FirmName: "Owner Firm",
            PhoneNumber: null,
            BillingAddressJson: "{}",
            SelectedSubscriptionPlaceholder: "Starter",
            Status: RegistrationDraftStatus.CheckoutPending));

        var attemptId = await service.CreateSubscriptionCheckoutAttemptAsync(new CreateSubscriptionCheckoutAttemptRequest(
            draftId,
            "Stripe",
            "sess_owner",
            "pi_owner",
            15.00m,
            "USD",
            SubscriptionCheckoutAttemptStatus.Initiated,
            null));

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.ProcessCheckoutPaymentResultAsync(new ProcessCheckoutPaymentResultRequest(
            attemptId,
            actor.Id,
            SubscriptionCheckoutAttemptStatus.Succeeded,
            null)));
    }

    [Fact]
    public async Task ProcessCheckoutPaymentResultAsync_Throws_WhenActorAccountDiffers_FromProvisionedTenant()
    {
        await using var context = CreateContext();
        var service = new OnboardingService(context);

        var now = DateTimeOffset.UtcNow;
        context.Accounts.Add(new Account
        {
            AccountId = 501,
            Name = "Provisioned User",
            FirmName = "Provisioned Firm",
            SubscriptionStatus = "Active",
            CreatedUtc = now,
            UpdatedUtc = now
        });
        await context.SaveChangesAsync();

        var actor = await CreateAccountantActorAsync(context, email: "provisioned@receiptfish.local", accountId: 999, suffix: "cross-tenant-actor");

        var draftId = await service.CreateRegistrationDraftAsync(new CreateRegistrationDraftRequest(
            Email: "provisioned@receiptfish.local",
            RegistrantName: "Provisioned User",
            FirmName: "Provisioned Firm",
            PhoneNumber: null,
            BillingAddressJson: "{}",
            SelectedSubscriptionPlaceholder: "Starter",
            Status: RegistrationDraftStatus.CheckoutPending));

        var attemptId = await service.CreateSubscriptionCheckoutAttemptAsync(new CreateSubscriptionCheckoutAttemptRequest(
            draftId,
            "Stripe",
            "sess_tenant",
            "pi_tenant",
            25.00m,
            "USD",
            SubscriptionCheckoutAttemptStatus.Initiated,
            null));

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.ProcessCheckoutPaymentResultAsync(new ProcessCheckoutPaymentResultRequest(
            attemptId,
            actor.Id,
            SubscriptionCheckoutAttemptStatus.Succeeded,
            null)));
    }

    [Fact]
    public async Task ProcessCheckoutPaymentResultFromProviderAsync_ReturnsNull_WhenNoAttemptMatchesIdentifiers()
    {
        await using var context = CreateContext();
        var service = new OnboardingService(context);

        var result = await service.ProcessCheckoutPaymentResultFromProviderAsync(
            new ProcessCheckoutPaymentResultFromProviderRequest(
                "Stripe",
                "sess_missing",
                "pi_missing",
                SubscriptionCheckoutAttemptStatus.Succeeded,
                null));

        Assert.Null(result);
    }

    [Fact]
    public async Task ProcessCheckoutPaymentResultFromProviderAsync_ProvisionsTenant_WhenSucceeded()
    {
        await using var context = CreateContext();
        var service = new OnboardingService(context);

        var draftId = await service.CreateRegistrationDraftAsync(new CreateRegistrationDraftRequest(
            Email: "provider-success@receiptfish.local",
            RegistrantName: "Provider Success",
            FirmName: "Provider Firm",
            PhoneNumber: "555-0200",
            BillingAddressJson: "{}",
            SelectedSubscriptionPlaceholder: "Starter",
            Status: RegistrationDraftStatus.CheckoutPending));

        await service.CreateSubscriptionCheckoutAttemptAsync(new CreateSubscriptionCheckoutAttemptRequest(
            draftId,
            "Stripe",
            "sess_provider_success",
            "pi_provider_success",
            39.99m,
            "USD",
            SubscriptionCheckoutAttemptStatus.Initiated,
            null));

        var result = await service.ProcessCheckoutPaymentResultFromProviderAsync(
            new ProcessCheckoutPaymentResultFromProviderRequest(
                "Stripe",
                "sess_provider_success",
                "pi_provider_success",
                SubscriptionCheckoutAttemptStatus.Succeeded,
                null));

        Assert.NotNull(result);
        Assert.Equal(SubscriptionCheckoutAttemptStatus.Succeeded, result!.CheckoutStatus);
        Assert.Equal(RegistrationDraftStatus.Completed, result.RegistrationDraftStatus);
        Assert.NotNull(result.AccountId);
        Assert.NotNull(result.AdminUserId);
        Assert.NotNull(result.CompanyId);

        var persistedAttempt = await context.SubscriptionCheckoutAttempts.SingleAsync(x => x.SubscriptionCheckoutAttemptId == result.SubscriptionCheckoutAttemptId);
        Assert.Equal(SubscriptionCheckoutAttemptStatus.Succeeded, persistedAttempt.Status);
    }

    private static async Task<ApplicationUser> CreateAccountantActorAsync(AppDbContext context, string email, long accountId, string suffix)
    {
        var now = DateTimeOffset.UtcNow;
        var actor = new ApplicationUser
        {
            Id = $"actor-{suffix}-{Guid.NewGuid():N}",
            AccountId = accountId,
            RoleType = RoleType.Accountant,
            DisplayName = $"Actor {suffix}",
            Email = email,
            UserName = email,
            NormalizedEmail = email.ToUpperInvariant(),
            NormalizedUserName = email.ToUpperInvariant(),
            IsActive = true,
            CreatedUtc = now,
            UpdatedUtc = now
        };

        context.Users.Add(actor);
        await context.SaveChangesAsync();
        return actor;
    }

    private static AppDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase($"onboarding-service-{Guid.NewGuid():N}")
            .Options;

        return new AppDbContext(options);
    }
}
