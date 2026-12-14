using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ReceiptFish.Web.Application.Onboarding;
using ReceiptFish.Web.Controllers;
using ReceiptFish.Web.Infrastructure.Persistence.Enums;
using Xunit;

namespace ReceiptFish.Tests;

public sealed class OnboardingControllerTests
{
    [Fact]
    public async Task CreateRegistrationDraft_ReturnsCreated_WithDraftId()
    {
        var service = new FakeOnboardingService
        {
            NextRegistrationDraftId = 123
        };

        var controller = new OnboardingController(service);

        var result = await controller.CreateRegistrationDraft(
            new CreateRegistrationDraftApiRequest
            {
                Email = "registrant@receiptfish.local",
                RegistrantName = "Registrant",
                FirmName = "Firm",
                BillingAddressJson = "{}",
                Status = RegistrationDraftStatus.CheckoutPending
            },
            CancellationToken.None);

        var created = Assert.IsType<CreatedResult>(result.Result);
        var response = Assert.IsType<CreateRegistrationDraftResponse>(created.Value);

        Assert.Equal(123, response.RegistrationDraftId);
    }

    [Fact]
    public async Task GetRegistrationDraft_ReturnsOk_WhenFound()
    {
        var service = new FakeOnboardingService
        {
            Draft = new RegistrationDraftSummary(
                12,
                "registrant@receiptfish.local",
                "Registrant",
                "Firm",
                "555-0101",
                "{}",
                "Starter",
                RegistrationDraftStatus.Draft,
                DateTimeOffset.UtcNow,
                DateTimeOffset.UtcNow)
        };

        var controller = new OnboardingController(service);

        var result = await controller.GetRegistrationDraft(12, CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<RegistrationDraftApiResponse>(ok.Value);

        Assert.Equal(12, response.RegistrationDraftId);
        Assert.Equal("registrant@receiptfish.local", response.Email);
    }

    [Fact]
    public async Task GetCheckoutAttempts_ReturnsOk_WhenDraftExists()
    {
        var now = DateTimeOffset.UtcNow;
        var service = new FakeOnboardingService
        {
            Attempts =
            [
                new SubscriptionCheckoutAttemptSummary(7, 12, "Stripe", "sess_1", "pi_1", 29.99m, "USD", SubscriptionCheckoutAttemptStatus.Initiated, null, now, now),
                new SubscriptionCheckoutAttemptSummary(8, 12, "Stripe", "sess_2", "pi_2", 29.99m, "USD", SubscriptionCheckoutAttemptStatus.Succeeded, null, now, now)
            ]
        };

        var controller = new OnboardingController(service);

        var result = await controller.GetCheckoutAttempts(12, CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<List<SubscriptionCheckoutAttemptApiResponse>>(ok.Value);

        Assert.Equal(2, response.Count);
        Assert.Equal(7, response[0].SubscriptionCheckoutAttemptId);
    }

    [Fact]
    public async Task MarkCheckoutPending_ReturnsNoContent_WhenUpdated()
    {
        var service = new FakeOnboardingService
        {
            MarkCheckoutPendingResult = true
        };

        var controller = new OnboardingController(service);

        var result = await controller.MarkCheckoutPending(12, CancellationToken.None);

        Assert.IsType<NoContentResult>(result);
    }

    [Fact]
    public async Task MarkCheckoutPending_ReturnsNotFound_WhenDraftMissing()
    {
        var service = new FakeOnboardingService
        {
            MarkCheckoutPendingResult = false
        };

        var controller = new OnboardingController(service);

        var result = await controller.MarkCheckoutPending(12, CancellationToken.None);

        var notFound = Assert.IsType<NotFoundObjectResult>(result);
        var problem = Assert.IsType<ProblemDetails>(notFound.Value);

        Assert.Equal(404, problem.Status);
    }

    [Fact]
    public async Task CreateSubscriptionCheckoutAttempt_ReturnsNotFound_WhenDraftMissing()
    {
        var service = new FakeOnboardingService
        {
            ThrowOnCreateCheckoutAttempt = true
        };

        var controller = new OnboardingController(service);

        var result = await controller.CreateSubscriptionCheckoutAttempt(
            new CreateSubscriptionCheckoutAttemptApiRequest
            {
                RegistrationDraftId = 999,
                PaymentProcessor = "Stripe",
                Amount = 29.99m,
                Currency = "USD"
            },
            CancellationToken.None);

        var notFound = Assert.IsType<NotFoundObjectResult>(result.Result);
        var problem = Assert.IsType<ProblemDetails>(notFound.Value);

        Assert.Equal(404, problem.Status);
    }

    [Fact]
    public async Task ProcessCheckoutPaymentResult_ReturnsOk_WhenProcessed()
    {
        var service = new FakeOnboardingService
        {
            PaymentResult = new OnboardingCompletionResult(
                8,
                12,
                SubscriptionCheckoutAttemptStatus.Succeeded,
                RegistrationDraftStatus.Completed,
                1001,
                "user-123",
                2002,
                false)
        };

        var controller = CreateController(service, "actor-1");

        var result = await controller.ProcessCheckoutPaymentResult(
            8,
            new ProcessCheckoutPaymentResultApiRequest
            {
                PaymentStatus = SubscriptionCheckoutAttemptStatus.Succeeded,
                FailureReason = null
            },
            CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ProcessCheckoutPaymentResultApiResponse>(ok.Value);

        Assert.Equal(8, response.SubscriptionCheckoutAttemptId);
        Assert.Equal(1001, response.AccountId);
        Assert.False(response.IsIdempotentReplay);
    }

    [Fact]
    public async Task ProcessCheckoutPaymentResult_ReturnsNotFound_WhenAttemptMissing()
    {
        var service = new FakeOnboardingService
        {
            ThrowOnProcessPaymentResult = true
        };

        var controller = CreateController(service, "actor-1");

        var result = await controller.ProcessCheckoutPaymentResult(
            999,
            new ProcessCheckoutPaymentResultApiRequest
            {
                PaymentStatus = SubscriptionCheckoutAttemptStatus.Succeeded,
                FailureReason = null
            },
            CancellationToken.None);

        var notFound = Assert.IsType<NotFoundObjectResult>(result.Result);
        var problem = Assert.IsType<ProblemDetails>(notFound.Value);

        Assert.Equal(404, problem.Status);
    }

    [Fact]
    public async Task ProcessCheckoutPaymentResult_ReturnsForbidden_WhenActorUnauthorized()
    {
        var service = new FakeOnboardingService
        {
            ThrowUnauthorizedOnProcessPaymentResult = true
        };

        var controller = CreateController(service, "actor-unauthorized");

        var result = await controller.ProcessCheckoutPaymentResult(
            8,
            new ProcessCheckoutPaymentResultApiRequest
            {
                PaymentStatus = SubscriptionCheckoutAttemptStatus.Succeeded,
                FailureReason = null
            },
            CancellationToken.None);

        var forbidden = Assert.IsType<ObjectResult>(result.Result);
        Assert.Equal(StatusCodes.Status403Forbidden, forbidden.StatusCode);
    }

    [Fact]
    public async Task ProcessCheckoutPaymentResult_ReturnsForbidden_WhenActorClaimMissing()
    {
        var service = new FakeOnboardingService();
        var controller = new OnboardingController(service);

        var result = await controller.ProcessCheckoutPaymentResult(
            8,
            new ProcessCheckoutPaymentResultApiRequest
            {
                PaymentStatus = SubscriptionCheckoutAttemptStatus.Succeeded,
                FailureReason = null
            },
            CancellationToken.None);

        Assert.IsType<ForbidResult>(result.Result);
    }

    private static OnboardingController CreateController(IOnboardingService service, string actorId)
    {
        var controller = new OnboardingController(service)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(new ClaimsIdentity(
                    [
                        new Claim(ClaimTypes.NameIdentifier, actorId)
                    ], "TestAuth"))
                }
            }
        };

        return controller;
    }

    private sealed class FakeOnboardingService : IOnboardingService
    {
        public long NextRegistrationDraftId { get; init; } = 1;
        public long NextCheckoutAttemptId { get; init; } = 1;
        public bool ThrowOnCreateCheckoutAttempt { get; init; }
        public bool ThrowOnProcessPaymentResult { get; init; }
        public bool ThrowUnauthorizedOnProcessPaymentResult { get; init; }
        public RegistrationDraftSummary? Draft { get; init; }
        public IReadOnlyList<SubscriptionCheckoutAttemptSummary> Attempts { get; init; } = Array.Empty<SubscriptionCheckoutAttemptSummary>();
        public bool ThrowOnGetAttempts { get; init; }
        public bool MarkCheckoutPendingResult { get; init; }
        public OnboardingCompletionResult PaymentResult { get; init; } = new(
            1,
            1,
            SubscriptionCheckoutAttemptStatus.Succeeded,
            RegistrationDraftStatus.Completed,
            1,
            "user-1",
            1,
            false);

        public Task<long> CreateRegistrationDraftAsync(CreateRegistrationDraftRequest request, CancellationToken cancellationToken = default)
            => Task.FromResult(NextRegistrationDraftId);

        public Task<long> CreateSubscriptionCheckoutAttemptAsync(CreateSubscriptionCheckoutAttemptRequest request, CancellationToken cancellationToken = default)
        {
            if (ThrowOnCreateCheckoutAttempt)
            {
                throw new InvalidOperationException("Registration draft 999 was not found.");
            }

            return Task.FromResult(NextCheckoutAttemptId);
        }

        public Task<RegistrationDraftSummary?> GetRegistrationDraftAsync(long registrationDraftId, CancellationToken cancellationToken = default)
            => Task.FromResult(Draft);

        public Task<IReadOnlyList<SubscriptionCheckoutAttemptSummary>> GetSubscriptionCheckoutAttemptsAsync(long registrationDraftId, CancellationToken cancellationToken = default)
        {
            if (ThrowOnGetAttempts)
            {
                throw new InvalidOperationException($"Registration draft {registrationDraftId} was not found.");
            }

            return Task.FromResult(Attempts);
        }

        public Task<bool> MarkRegistrationDraftCheckoutPendingAsync(long registrationDraftId, CancellationToken cancellationToken = default)
            => Task.FromResult(MarkCheckoutPendingResult);

        public Task<OnboardingCompletionResult> ProcessCheckoutPaymentResultAsync(ProcessCheckoutPaymentResultRequest request, CancellationToken cancellationToken = default)
        {
            if (ThrowOnProcessPaymentResult)
            {
                throw new InvalidOperationException($"Subscription checkout attempt {request.SubscriptionCheckoutAttemptId} was not found.");
            }

            if (ThrowUnauthorizedOnProcessPaymentResult)
            {
                throw new UnauthorizedAccessException($"User {request.ActorId} is forbidden.");
            }

            return Task.FromResult(PaymentResult);
        }

        public Task<OnboardingCompletionResult?> ProcessCheckoutPaymentResultFromProviderAsync(ProcessCheckoutPaymentResultFromProviderRequest request, CancellationToken cancellationToken = default)
            => Task.FromResult<OnboardingCompletionResult?>(PaymentResult);
    }
}
