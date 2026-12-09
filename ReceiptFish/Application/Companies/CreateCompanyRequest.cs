namespace ReceiptFish.Web.Application.Companies;

public sealed record CreateCompanyRequest(
    long AccountId,
    string ActorId,
    string Name,
    string? Notes,
    bool IsActive);
