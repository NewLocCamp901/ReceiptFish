namespace ReceiptFish.Web.Application.Users;

public interface IUsersService
{
    Task<IReadOnlyList<ClientUserSummary>> GetClientUsersAsync(long accountId, long companyId, string actorId, CancellationToken cancellationToken = default);
    Task<string> CreateClientUserAsync(CreateClientUserRequest request, CancellationToken cancellationToken = default);
    Task<bool> UpdateClientUserAsync(UpdateClientUserRequest request, CancellationToken cancellationToken = default);
}

public sealed record ClientUserSummary(
    string UserId,
    long AccountId,
    long CompanyId,
    string Email,
    string DisplayName,
    string? PhoneNumber,
    bool IsActive,
    DateTimeOffset CreatedUtc,
    DateTimeOffset UpdatedUtc);
