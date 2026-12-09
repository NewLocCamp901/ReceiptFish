namespace ReceiptFish.Web.Application.Companies;

public interface ICompaniesService
{
    Task<IReadOnlyList<CompanySummary>> GetCompaniesAsync(long accountId, string actorId, CancellationToken cancellationToken = default);
    Task<long> CreateCompanyAsync(CreateCompanyRequest request, CancellationToken cancellationToken = default);
    Task<bool> UpdateCompanyAsync(UpdateCompanyRequest request, CancellationToken cancellationToken = default);
}

public sealed record CompanySummary(
    long CompanyId,
    long AccountId,
    string Name,
    string? Notes,
    bool IsActive,
    DateTimeOffset CreatedUtc,
    DateTimeOffset UpdatedUtc);
