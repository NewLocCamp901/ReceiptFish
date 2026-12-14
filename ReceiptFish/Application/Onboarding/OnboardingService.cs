using Microsoft.EntityFrameworkCore;
using ReceiptFish.Web.Application.Abstractions;
using ReceiptFish.Web.Infrastructure.Identity;
using ReceiptFish.Web.Infrastructure.Persistence.Entities;
using ReceiptFish.Web.Infrastructure.Persistence.Enums;

namespace ReceiptFish.Web.Application.Onboarding;

public sealed class OnboardingService(IApplicationDbContext dbContext) : IOnboardingService
{
    public async Task<long> CreateRegistrationDraftAsync(CreateRegistrationDraftRequest request, CancellationToken cancellationToken = default)
    {
        var now = DateTimeOffset.UtcNow;

        var draft = new RegistrationDraft
        {
            Email = request.Email,
            RegistrantName = request.RegistrantName,
            FirmName = request.FirmName,
            PhoneNumber = request.PhoneNumber,
            BillingAddressJson = request.BillingAddressJson,
            SelectedSubscriptionPlaceholder = request.SelectedSubscriptionPlaceholder,
            Status = request.Status,
            CreatedUtc = now,
            UpdatedUtc = now
        };

        dbContext.RegistrationDrafts.Add(draft);
        await dbContext.SaveChangesAsync(cancellationToken);

        return draft.RegistrationDraftId;
    }

    public async Task<long> CreateSubscriptionCheckoutAttemptAsync(CreateSubscriptionCheckoutAttemptRequest request, CancellationToken cancellationToken = default)
    {
        var draftExists = await dbContext.RegistrationDrafts
            .AnyAsync(x => x.RegistrationDraftId == request.RegistrationDraftId, cancellationToken);

        if (!draftExists)
        {
            throw new InvalidOperationException($"Registration draft {request.RegistrationDraftId} was not found.");
        }

        var now = DateTimeOffset.UtcNow;

        var attempt = new SubscriptionCheckoutAttempt
        {
            RegistrationDraftId = request.RegistrationDraftId,
            PaymentProcessor = request.PaymentProcessor,
            ProcessorSessionId = request.ProcessorSessionId,
            ProcessorPaymentIntentId = request.ProcessorPaymentIntentId,
            Amount = request.Amount,
            Currency = request.Currency,
            Status = request.Status,
            FailureReason = request.FailureReason,
            CreatedUtc = now,
            UpdatedUtc = now
        };

        dbContext.SubscriptionCheckoutAttempts.Add(attempt);
        await dbContext.SaveChangesAsync(cancellationToken);

        return attempt.SubscriptionCheckoutAttemptId;
    }

    public async Task<RegistrationDraftSummary?> GetRegistrationDraftAsync(long registrationDraftId, CancellationToken cancellationToken = default)
    {
        return await dbContext.RegistrationDrafts
            .AsNoTracking()
            .Where(x => x.RegistrationDraftId == registrationDraftId)
            .Select(x => new RegistrationDraftSummary(
                x.RegistrationDraftId,
                x.Email,
                x.RegistrantName,
                x.FirmName,
                x.PhoneNumber,
                x.BillingAddressJson,
                x.SelectedSubscriptionPlaceholder,
                x.Status,
                x.CreatedUtc,
                x.UpdatedUtc))
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<SubscriptionCheckoutAttemptSummary>> GetSubscriptionCheckoutAttemptsAsync(long registrationDraftId, CancellationToken cancellationToken = default)
    {
        var draftExists = await dbContext.RegistrationDrafts
            .AnyAsync(x => x.RegistrationDraftId == registrationDraftId, cancellationToken);

        if (!draftExists)
        {
            throw new InvalidOperationException($"Registration draft {registrationDraftId} was not found.");
        }

        return await dbContext.SubscriptionCheckoutAttempts
            .AsNoTracking()
            .Where(x => x.RegistrationDraftId == registrationDraftId)
            .OrderByDescending(x => x.CreatedUtc)
            .Select(x => new SubscriptionCheckoutAttemptSummary(
                x.SubscriptionCheckoutAttemptId,
                x.RegistrationDraftId,
                x.PaymentProcessor,
                x.ProcessorSessionId,
                x.ProcessorPaymentIntentId,
                x.Amount,
                x.Currency,
                x.Status,
                x.FailureReason,
                x.CreatedUtc,
                x.UpdatedUtc))
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> MarkRegistrationDraftCheckoutPendingAsync(long registrationDraftId, CancellationToken cancellationToken = default)
    {
        var draft = await dbContext.RegistrationDrafts
            .SingleOrDefaultAsync(x => x.RegistrationDraftId == registrationDraftId, cancellationToken);

        if (draft is null)
        {
            return false;
        }

        draft.Status = RegistrationDraftStatus.CheckoutPending;
        draft.UpdatedUtc = DateTimeOffset.UtcNow;

        await dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<OnboardingCompletionResult> ProcessCheckoutPaymentResultAsync(ProcessCheckoutPaymentResultRequest request, CancellationToken cancellationToken = default)
    {
        var attempt = await dbContext.SubscriptionCheckoutAttempts
            .SingleOrDefaultAsync(x => x.SubscriptionCheckoutAttemptId == request.SubscriptionCheckoutAttemptId, cancellationToken);

        if (attempt is null)
        {
            throw new InvalidOperationException($"Subscription checkout attempt {request.SubscriptionCheckoutAttemptId} was not found.");
        }

        var actor = await dbContext.Users
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == request.ActorId, cancellationToken);

        if (actor is null || !actor.IsActive)
        {
            throw new UnauthorizedAccessException($"User {request.ActorId} is not valid for onboarding payment result processing.");
        }

        if (actor.RoleType != RoleType.Accountant)
        {
            throw new UnauthorizedAccessException($"User {request.ActorId} is not allowed to process onboarding payment results.");
        }

        return await ProcessCheckoutPaymentResultCoreAsync(
            attempt,
            request.PaymentStatus,
            request.FailureReason,
            actor,
            request.ActorId,
            cancellationToken);
    }

    public async Task<OnboardingCompletionResult?> ProcessCheckoutPaymentResultFromProviderAsync(ProcessCheckoutPaymentResultFromProviderRequest request, CancellationToken cancellationToken = default)
    {
        var paymentProcessor = request.PaymentProcessor.Trim();
        var hasSessionId = !string.IsNullOrWhiteSpace(request.ProcessorSessionId);
        var hasPaymentIntentId = !string.IsNullOrWhiteSpace(request.ProcessorPaymentIntentId);

        if (string.IsNullOrWhiteSpace(paymentProcessor) || (!hasSessionId && !hasPaymentIntentId))
        {
            return null;
        }

        var processorSessionId = request.ProcessorSessionId;
        var processorPaymentIntentId = request.ProcessorPaymentIntentId;

        var attempt = await dbContext.SubscriptionCheckoutAttempts
            .Where(x => x.PaymentProcessor == paymentProcessor &&
                        ((hasSessionId && x.ProcessorSessionId == processorSessionId) ||
                         (hasPaymentIntentId && x.ProcessorPaymentIntentId == processorPaymentIntentId)))
            .OrderByDescending(x => x.CreatedUtc)
            .FirstOrDefaultAsync(cancellationToken);

        if (attempt is null)
        {
            return null;
        }

        return await ProcessCheckoutPaymentResultCoreAsync(
            attempt,
            request.PaymentStatus,
            request.FailureReason,
            actor: null,
            actorId: null,
            cancellationToken);
    }

    private async Task<OnboardingCompletionResult> ProcessCheckoutPaymentResultCoreAsync(
        SubscriptionCheckoutAttempt attempt,
        SubscriptionCheckoutAttemptStatus paymentStatus,
        string? failureReason,
        ApplicationUser? actor,
        string? actorId,
        CancellationToken cancellationToken)
    {
        var draft = await dbContext.RegistrationDrafts
            .SingleAsync(x => x.RegistrationDraftId == attempt.RegistrationDraftId, cancellationToken);

        var existingAccount = await dbContext.Accounts
            .SingleOrDefaultAsync(
                x => x.Name == draft.RegistrantName && x.FirmName == draft.FirmName,
                cancellationToken);

        if (actor is not null)
        {
            if (existingAccount is not null && actor.AccountId != existingAccount.AccountId)
            {
                throw new UnauthorizedAccessException($"User {actorId} cannot process onboarding payment result outside their account boundary.");
            }

            if (existingAccount is null && !string.Equals(actor.Email, draft.Email, StringComparison.OrdinalIgnoreCase))
            {
                throw new UnauthorizedAccessException($"User {actorId} cannot process onboarding payment result for another registrant.");
            }
        }

        var now = DateTimeOffset.UtcNow;
        var wasAlreadyCompleted = draft.Status == RegistrationDraftStatus.Completed;

        attempt.Status = paymentStatus;
        attempt.FailureReason = failureReason;
        attempt.UpdatedUtc = now;

        if (paymentStatus != SubscriptionCheckoutAttemptStatus.Succeeded)
        {
            if (!wasAlreadyCompleted)
            {
                draft.UpdatedUtc = now;
            }

            await dbContext.SaveChangesAsync(cancellationToken);

            return new OnboardingCompletionResult(
                attempt.SubscriptionCheckoutAttemptId,
                draft.RegistrationDraftId,
                attempt.Status,
                draft.Status,
                null,
                null,
                null,
                wasAlreadyCompleted);
        }

        draft.Status = RegistrationDraftStatus.Completed;
        draft.UpdatedUtc = now;

        var account = existingAccount;

        var isReplay = wasAlreadyCompleted;

        if (account is null)
        {
            account = new Account
            {
                Name = draft.RegistrantName,
                FirmName = draft.FirmName,
                SubscriptionStatus = "Active",
                CreatedUtc = now,
                UpdatedUtc = now
            };

            dbContext.Accounts.Add(account);
            isReplay = false;
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        var adminUser = await dbContext.Users
            .SingleOrDefaultAsync(
                x => x.AccountId == account.AccountId && x.Email == draft.Email,
                cancellationToken);

        if (adminUser is null)
        {
            adminUser = new ApplicationUser
            {
                AccountId = account.AccountId,
                RoleType = RoleType.Accountant,
                DisplayName = draft.RegistrantName,
                Email = draft.Email,
                UserName = draft.Email,
                NormalizedEmail = draft.Email.ToUpperInvariant(),
                NormalizedUserName = draft.Email.ToUpperInvariant(),
                PhoneNumber = draft.PhoneNumber,
                IsActive = true,
                CreatedUtc = now,
                UpdatedUtc = now
            };

            dbContext.Users.Add(adminUser);
            isReplay = false;
        }

        var defaultCompanyName = $"{draft.FirmName} - Primary";
        var company = await dbContext.Companies
            .SingleOrDefaultAsync(
                x => x.AccountId == account.AccountId && x.Name == defaultCompanyName,
                cancellationToken);

        if (company is null)
        {
            company = new Company
            {
                AccountId = account.AccountId,
                Name = defaultCompanyName,
                Notes = "Default company provisioned during onboarding completion.",
                IsActive = true,
                CreatedUtc = now,
                UpdatedUtc = now
            };

            dbContext.Companies.Add(company);
            isReplay = false;
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        return new OnboardingCompletionResult(
            attempt.SubscriptionCheckoutAttemptId,
            draft.RegistrationDraftId,
            attempt.Status,
            draft.Status,
            account.AccountId,
            adminUser.Id,
            company.CompanyId,
            isReplay);
    }
}
