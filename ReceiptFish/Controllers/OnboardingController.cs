using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ReceiptFish.Web.Application.Onboarding;
using ReceiptFish.Web.Infrastructure.Identity;
using ReceiptFish.Web.Infrastructure.Persistence.Enums;

namespace ReceiptFish.Web.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class OnboardingController(IOnboardingService onboardingService) : ControllerBase
{
    [HttpPost("registration-drafts")]
    [ProducesResponseType<CreateRegistrationDraftResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<CreateRegistrationDraftResponse>> CreateRegistrationDraft(
        [FromBody] CreateRegistrationDraftApiRequest request,
        CancellationToken cancellationToken)
    {
        var draftId = await onboardingService.CreateRegistrationDraftAsync(
            new CreateRegistrationDraftRequest(
                request.Email,
                request.RegistrantName,
                request.FirmName,
                request.PhoneNumber,
                request.BillingAddressJson,
                request.SelectedSubscriptionPlaceholder,
                request.Status),
            cancellationToken);

        var response = new CreateRegistrationDraftResponse(draftId);
        return Created($"/api/onboarding/registration-drafts/{draftId}", response);
    }

    [HttpGet("registration-drafts/{id:long}")]
    [ProducesResponseType<RegistrationDraftApiResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RegistrationDraftApiResponse>> GetRegistrationDraft(long id, CancellationToken cancellationToken)
    {
        var draft = await onboardingService.GetRegistrationDraftAsync(id, cancellationToken);
        if (draft is null)
        {
            return NotFound(new ProblemDetails
            {
                Title = "Registration draft was not found.",
                Detail = $"Registration draft {id} was not found.",
                Status = StatusCodes.Status404NotFound
            });
        }

        return Ok(new RegistrationDraftApiResponse(
            draft.RegistrationDraftId,
            draft.Email,
            draft.RegistrantName,
            draft.FirmName,
            draft.PhoneNumber,
            draft.BillingAddressJson,
            draft.SelectedSubscriptionPlaceholder,
            draft.Status,
            draft.CreatedUtc,
            draft.UpdatedUtc));
    }

    [HttpGet("registration-drafts/{id:long}/checkout-attempts")]
    [ProducesResponseType<IReadOnlyList<SubscriptionCheckoutAttemptApiResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<SubscriptionCheckoutAttemptApiResponse>>> GetCheckoutAttempts(long id, CancellationToken cancellationToken)
    {
        try
        {
            var attempts = await onboardingService.GetSubscriptionCheckoutAttemptsAsync(id, cancellationToken);

            var response = attempts
                .Select(x => new SubscriptionCheckoutAttemptApiResponse(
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
                .ToList();

            return Ok(response);
        }
        catch (InvalidOperationException ex)
        {
            return NotFound(new ProblemDetails
            {
                Title = "Registration draft was not found.",
                Detail = ex.Message,
                Status = StatusCodes.Status404NotFound
            });
        }
    }

    [HttpPost("registration-drafts/{id:long}/checkout-pending")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> MarkCheckoutPending(long id, CancellationToken cancellationToken)
    {
        var updated = await onboardingService.MarkRegistrationDraftCheckoutPendingAsync(id, cancellationToken);
        if (!updated)
        {
            return NotFound(new ProblemDetails
            {
                Title = "Registration draft was not found.",
                Detail = $"Registration draft {id} was not found.",
                Status = StatusCodes.Status404NotFound
            });
        }

        return NoContent();
    }

    [HttpPost("subscription-checkout-attempts")]
    [ProducesResponseType<CreateSubscriptionCheckoutAttemptResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CreateSubscriptionCheckoutAttemptResponse>> CreateSubscriptionCheckoutAttempt(
        [FromBody] CreateSubscriptionCheckoutAttemptApiRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var attemptId = await onboardingService.CreateSubscriptionCheckoutAttemptAsync(
                new CreateSubscriptionCheckoutAttemptRequest(
                    request.RegistrationDraftId,
                    request.PaymentProcessor,
                    request.ProcessorSessionId,
                    request.ProcessorPaymentIntentId,
                    request.Amount,
                    request.Currency,
                    request.Status,
                    request.FailureReason),
                cancellationToken);

            var response = new CreateSubscriptionCheckoutAttemptResponse(attemptId);
            return Created($"/api/onboarding/subscription-checkout-attempts/{attemptId}", response);
        }
        catch (InvalidOperationException ex)
        {
            return NotFound(new ProblemDetails
            {
                Title = "Registration draft was not found.",
                Detail = ex.Message,
                Status = StatusCodes.Status404NotFound
            });
        }
    }

    [HttpPost("subscription-checkout-attempts/{id:long}/payment-result")]
    [Authorize(Policy = AuthPolicies.AccountantOnly)]
    [ProducesResponseType<ProcessCheckoutPaymentResultApiResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ProcessCheckoutPaymentResultApiResponse>> ProcessCheckoutPaymentResult(
        long id,
        [FromBody] ProcessCheckoutPaymentResultApiRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryResolveActorId(out var actorId))
        {
            return Forbid();
        }

        try
        {
            var result = await onboardingService.ProcessCheckoutPaymentResultAsync(
                new ProcessCheckoutPaymentResultRequest(
                    id,
                    actorId,
                    request.PaymentStatus,
                    request.FailureReason),
                cancellationToken);

            return Ok(new ProcessCheckoutPaymentResultApiResponse(
                result.SubscriptionCheckoutAttemptId,
                result.RegistrationDraftId,
                result.CheckoutStatus,
                result.RegistrationDraftStatus,
                result.AccountId,
                result.AdminUserId,
                result.CompanyId,
                result.IsIdempotentReplay));
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new ProblemDetails
            {
                Title = "Forbidden.",
                Detail = ex.Message,
                Status = StatusCodes.Status403Forbidden
            });
        }
        catch (InvalidOperationException ex)
        {
            return NotFound(new ProblemDetails
            {
                Title = "Subscription checkout attempt was not found.",
                Detail = ex.Message,
                Status = StatusCodes.Status404NotFound
            });
        }
    }

    private bool TryResolveActorId(out string actorId)
    {
        actorId = User?.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        return !string.IsNullOrWhiteSpace(actorId);
    }
}

public sealed record CreateRegistrationDraftApiRequest
{
    [Required, EmailAddress]
    public required string Email { get; init; }

    [Required, MaxLength(200)]
    public required string RegistrantName { get; init; }

    [Required, MaxLength(200)]
    public required string FirmName { get; init; }

    [MaxLength(32)]
    public string? PhoneNumber { get; init; }

    [Required]
    public required string BillingAddressJson { get; init; }

    [MaxLength(100)]
    public string? SelectedSubscriptionPlaceholder { get; init; }

    public RegistrationDraftStatus Status { get; init; } = RegistrationDraftStatus.Draft;
}

public sealed record CreateRegistrationDraftResponse(long RegistrationDraftId);

public sealed record RegistrationDraftApiResponse(
    long RegistrationDraftId,
    string Email,
    string RegistrantName,
    string FirmName,
    string? PhoneNumber,
    string BillingAddressJson,
    string? SelectedSubscriptionPlaceholder,
    RegistrationDraftStatus Status,
    DateTimeOffset CreatedUtc,
    DateTimeOffset UpdatedUtc);

public sealed record CreateSubscriptionCheckoutAttemptApiRequest
{
    [Range(1, long.MaxValue)]
    public long RegistrationDraftId { get; init; }

    [Required, MaxLength(50)]
    public required string PaymentProcessor { get; init; }

    [MaxLength(200)]
    public string? ProcessorSessionId { get; init; }

    [MaxLength(200)]
    public string? ProcessorPaymentIntentId { get; init; }

    [Range(typeof(decimal), "0.01", "999999999")]
    public decimal Amount { get; init; }

    [Required, MaxLength(10)]
    public required string Currency { get; init; }

    public SubscriptionCheckoutAttemptStatus Status { get; init; } = SubscriptionCheckoutAttemptStatus.Initiated;

    public string? FailureReason { get; init; }
}

public sealed record CreateSubscriptionCheckoutAttemptResponse(long SubscriptionCheckoutAttemptId);

public sealed record ProcessCheckoutPaymentResultApiRequest
{
    public SubscriptionCheckoutAttemptStatus PaymentStatus { get; init; }

    [MaxLength(2000)]
    public string? FailureReason { get; init; }
}

public sealed record ProcessCheckoutPaymentResultApiResponse(
    long SubscriptionCheckoutAttemptId,
    long RegistrationDraftId,
    SubscriptionCheckoutAttemptStatus CheckoutStatus,
    RegistrationDraftStatus RegistrationDraftStatus,
    long? AccountId,
    string? AdminUserId,
    long? CompanyId,
    bool IsIdempotentReplay);

public sealed record SubscriptionCheckoutAttemptApiResponse(
    long SubscriptionCheckoutAttemptId,
    long RegistrationDraftId,
    string PaymentProcessor,
    string? ProcessorSessionId,
    string? ProcessorPaymentIntentId,
    decimal Amount,
    string Currency,
    SubscriptionCheckoutAttemptStatus Status,
    string? FailureReason,
    DateTimeOffset CreatedUtc,
    DateTimeOffset UpdatedUtc);
