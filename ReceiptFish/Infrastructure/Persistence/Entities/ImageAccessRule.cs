namespace ReceiptFish.Web.Infrastructure.Persistence.Entities;

public sealed class ImageAccessRule
{
    public long ImageAccessRuleId { get; set; }
    public long AccountId { get; set; }
    public long ImageId { get; set; }
    public Image? Image { get; set; }
    public string UserId { get; set; } = string.Empty;
    public bool CanRead { get; set; }
    public bool CanWrite { get; set; }
    public bool CanDelete { get; set; }
    public string GrantedByUserId { get; set; } = string.Empty;
    public DateTimeOffset CreatedUtc { get; set; }
}
