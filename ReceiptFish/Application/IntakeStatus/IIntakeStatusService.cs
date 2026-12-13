namespace ReceiptFish.Web.Application.IntakeStatus;

public interface IIntakeStatusService
{
    Task<IReadOnlyList<IntakeStatusItem>> GetFeedAsync(IntakeStatusFeedRequest request, CancellationToken cancellationToken = default);
}

public sealed record IntakeStatusFeedRequest(
    long AccountId,
    string ActorId,
    long? CompanyId,
    int Take);

public sealed record IntakeStatusItem(
    string Channel,
    long MessageId,
    long CompanyId,
    string Sender,
    string ProcessingStatus,
    DateTimeOffset ReceivedUtc,
    DateTimeOffset? ProcessedUtc,
    string PreviewText,
    string? ErrorMessage);
