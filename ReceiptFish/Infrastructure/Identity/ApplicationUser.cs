using Microsoft.AspNetCore.Identity;
using ReceiptFish.Web.Infrastructure.Persistence.Enums;

namespace ReceiptFish.Web.Infrastructure.Identity;

public sealed class ApplicationUser : IdentityUser
{
    public long AccountId { get; set; }
    public RoleType RoleType { get; set; } = RoleType.Client;
    public string DisplayName { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public DateTimeOffset CreatedUtc { get; set; }
    public DateTimeOffset UpdatedUtc { get; set; }
}
