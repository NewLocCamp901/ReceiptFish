using ReceiptFish.Web.Infrastructure.Persistence.Enums;

namespace ReceiptFish.Web.Application.Onboarding;

public sealed record CreateRegistrationDraftRequest(
    string Email,
    string RegistrantName,
    string FirmName,
    string? PhoneNumber,
    string BillingAddressJson,
    string? SelectedSubscriptionPlaceholder,
    RegistrationDraftStatus Status);
