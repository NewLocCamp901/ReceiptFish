using ReceiptFish.Web.Infrastructure.Persistence.Enums;

namespace ReceiptFish.Web.Infrastructure.Persistence.Entities;

public sealed class UserPermissionScope
{
    public long UserPermissionScopeId { get; set; }
    public long AccountId { get; set; }
    public string UserId { get; set; } = string.Empty;
    public PermissionScopeType ScopeType { get; set; }
    public long? ScopeCompanyId { get; set; }
    public string? ScopeClientUserId { get; set; }
    public bool IsAdministrator { get; set; }
    public bool CanRead { get; set; }
    public bool CanWrite { get; set; }
    public bool CanDelete { get; set; }
    public DateTimeOffset CreatedUtc { get; set; }
}
