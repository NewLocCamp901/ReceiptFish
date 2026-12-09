namespace ReceiptFish.Web.Infrastructure.Persistence.Entities;

public sealed class UploadPointsMonthly
{
    public long UploadPointsMonthlyId { get; set; }
    public long AccountId { get; set; }
    public string YearMonth { get; set; } = string.Empty;
    public int PointsTotal { get; set; }
    public DateTimeOffset CreatedUtc { get; set; }
    public DateTimeOffset UpdatedUtc { get; set; }
}
