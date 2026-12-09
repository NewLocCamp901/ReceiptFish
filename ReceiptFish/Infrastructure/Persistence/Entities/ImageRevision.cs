namespace ReceiptFish.Web.Infrastructure.Persistence.Entities;

public sealed class ImageRevision
{
    public long ImageRevisionId { get; set; }
    public long ImageId { get; set; }
    public long AccountId { get; set; }
    public string EditedByUserId { get; set; } = string.Empty;
    public string PreviousObjectKey { get; set; } = string.Empty;
    public string NewObjectKey { get; set; } = string.Empty;
    public string? RevisionNotes { get; set; }
    public DateTimeOffset CreatedUtc { get; set; }
}
