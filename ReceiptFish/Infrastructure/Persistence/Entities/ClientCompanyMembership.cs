namespace ReceiptFish.Web.Infrastructure.Persistence.Entities;

public sealed class ClientCompanyMembership
{
    public long ClientCompanyMembershipId { get; set; }
    public long AccountId { get; set; }
    public string ClientUserId { get; set; } = string.Empty;
    public long CompanyId { get; set; }
    public DateTimeOffset CreatedUtc { get; set; }
}
