namespace ReceiptFish.Web.Application.Users;

public sealed record UpdateClientUserRequest(
    string UserId,
    long AccountId,
    long CompanyId,
    string ActorId,
    string Email,
    string DisplayName,
    string? PhoneNumber,
    bool IsActive);
