namespace ReceiptFish.Web.Infrastructure.Persistence.Entities;

public sealed class Company
{
    public long CompanyId { get; set; }
    public long AccountId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Notes { get; set; }
    public bool IsActive { get; set; }
    public DateTimeOffset CreatedUtc { get; set; }
    public DateTimeOffset UpdatedUtc { get; set; }

    public Account Account { get; set; } = null!;
}
