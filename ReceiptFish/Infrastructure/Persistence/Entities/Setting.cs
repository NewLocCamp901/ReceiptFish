namespace ReceiptFish.Web.Infrastructure.Persistence.Entities;

public sealed class Setting
{
    public long SettingId { get; set; }
    public long AccountId { get; set; }
    public string Category { get; set; } = string.Empty;
    public string Key { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
    public DateTimeOffset CreatedUtc { get; set; }
    public DateTimeOffset UpdatedUtc { get; set; }
}
