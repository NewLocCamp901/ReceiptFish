namespace ReceiptFish.Web.Application.Companies;

public sealed record UpdateCompanyRequest(
    long CompanyId,
    long AccountId,
    string ActorId,
    string Name,
    string? Notes,
    bool IsActive);
