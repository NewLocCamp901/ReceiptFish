using Microsoft.EntityFrameworkCore;
using ReceiptFish.Web.Application.Abstractions;
using ReceiptFish.Web.Infrastructure.Persistence.Enums;

namespace ReceiptFish.Web.Application.IntakeStatus;

public sealed class IntakeStatusService(IApplicationDbContext dbContext) : IIntakeStatusService
{
    public async Task<IReadOnlyList<IntakeStatusItem>> GetFeedAsync(IntakeStatusFeedRequest request, CancellationToken cancellationToken = default)
    {
        var take = Math.Clamp(request.Take, 1, 200);

        var actor = await GetActorAsync(request.AccountId, request.ActorId, cancellationToken);
        var readableCompanyIds = await GetReadableCompanyIdsAsync(actor, request.AccountId, cancellationToken);

        if (request.CompanyId.HasValue && !readableCompanyIds.Contains(request.CompanyId.Value))
        {
            throw new UnauthorizedAccessException("The actor does not have read access to the selected company.");
        }

        var scopedCompanyIds = request.CompanyId.HasValue
            ? [request.CompanyId.Value]
            : readableCompanyIds;

        var emailItems = await dbContext.InboundEmailMessages
            .AsNoTracking()
            .Where(x => x.AccountId == request.AccountId)
            .Where(x => x.ResolvedCompanyId != null && scopedCompanyIds.Contains(x.ResolvedCompanyId.Value))
            .Select(x => new IntakeStatusItem(
                "Email",
                x.InboundEmailMessageId,
                x.ResolvedCompanyId!.Value,
                x.SenderEmail,
                x.ProcessingStatus,
                x.ReceivedUtc,
                x.ProcessedUtc,
                x.Subject,
                x.ErrorMessage))
            .ToListAsync(cancellationToken);

        var smsItems = await dbContext.InboundSmsMessages
            .AsNoTracking()
            .Where(x => x.AccountId == request.AccountId)
            .Where(x => x.ResolvedCompanyId != null && scopedCompanyIds.Contains(x.ResolvedCompanyId.Value))
            .Select(x => new IntakeStatusItem(
                "Sms",
                x.InboundSmsMessageId,
                x.ResolvedCompanyId!.Value,
                x.SenderPhoneNumber,
                x.ProcessingStatus,
                x.ReceivedUtc,
                x.ProcessedUtc,
                x.MessageBody,
                x.ErrorMessage))
            .ToListAsync(cancellationToken);

        return emailItems
            .Concat(smsItems)
            .OrderByDescending(x => x.ReceivedUtc)
            .Take(take)
            .ToList();
    }

    private async Task<Infrastructure.Identity.ApplicationUser> GetActorAsync(long accountId, string actorId, CancellationToken cancellationToken)
    {
        var actor = await dbContext.Users
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.AccountId == accountId && x.Id == actorId && x.IsActive, cancellationToken);

        if (actor is null)
        {
            throw new UnauthorizedAccessException("The actor is invalid or inactive.");
        }

        return actor;
    }

    private async Task<HashSet<long>> GetReadableCompanyIdsAsync(Infrastructure.Identity.ApplicationUser actor, long accountId, CancellationToken cancellationToken)
    {
        if (actor.RoleType == RoleType.Client)
        {
            return await dbContext.ClientCompanyMemberships
                .AsNoTracking()
                .Where(x => x.AccountId == accountId && x.ClientUserId == actor.Id)
                .Select(x => x.CompanyId)
                .ToHashSetAsync(cancellationToken);
        }

        return await dbContext.UserPermissionScopes
            .AsNoTracking()
            .Where(x =>
                x.AccountId == accountId &&
                x.UserId == actor.Id &&
                x.ScopeType == PermissionScopeType.Company &&
                x.ScopeCompanyId != null &&
                (x.CanRead || x.IsAdministrator))
            .Select(x => x.ScopeCompanyId!.Value)
            .ToHashSetAsync(cancellationToken);
    }
}
