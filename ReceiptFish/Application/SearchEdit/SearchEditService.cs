using Microsoft.EntityFrameworkCore;
using ReceiptFish.Web.Application.Abstractions;
using ReceiptFish.Web.Application.Uploads;
using ReceiptFish.Web.Infrastructure.Persistence.Entities;
using ReceiptFish.Web.Infrastructure.Persistence.Enums;

namespace ReceiptFish.Web.Application.SearchEdit;

public sealed class SearchEditService(IApplicationDbContext dbContext, IFileStorageService fileStorageService) : ISearchEditService
{
    public const long MaxFileSizeBytes = 5 * 1024 * 1024;

    private static readonly HashSet<string> AllowedContentTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "application/pdf",
        "image/jpeg",
        "image/png",
        "application/vnd.openxmlformats-officedocument.wordprocessingml.document"
    };

    public async Task<IReadOnlyList<SearchImageSummary>> SearchImagesAsync(SearchImagesRequest request, CancellationToken cancellationToken = default)
    {
        var actor = await GetActorAsync(request.AccountId, request.ActorId, cancellationToken);
        var access = await BuildAccessContextAsync(request.AccountId, actor, cancellationToken);

        if (request.CompanyId.HasValue && !access.ReadableCompanyIds.Contains(request.CompanyId.Value))
        {
            throw new UnauthorizedAccessException($"User {actor.Id} does not have read access to company {request.CompanyId.Value} in account {request.AccountId}.");
        }

        var companyIds = request.CompanyId.HasValue
            ? new List<long> { request.CompanyId.Value }
            : access.ReadableCompanyIds.ToList();

        if (companyIds.Count == 0)
        {
            throw new UnauthorizedAccessException($"User {actor.Id} does not have read access to images in account {request.AccountId}.");
        }

        var normalizedQuery = request.Query?.Trim();
        var take = Math.Clamp(request.Take, 1, 200);

        var query = dbContext.Images
            .AsNoTracking()
            .Where(x => x.AccountId == request.AccountId && companyIds.Contains(x.CompanyId))
            .Join(
                dbContext.Companies.AsNoTracking(),
                image => image.CompanyId,
                company => company.CompanyId,
                (image, company) => new { image, company });

        if (!string.IsNullOrWhiteSpace(normalizedQuery))
        {
            query = query.Where(x =>
                EF.Functions.Like(x.image.FileName, $"%{normalizedQuery}%") ||
                EF.Functions.Like(x.image.InputText, $"%{normalizedQuery}%") ||
                EF.Functions.Like(x.company.Name, $"%{normalizedQuery}%"));
        }

        return await query
            .OrderByDescending(x => x.image.UpdatedUtc)
            .Take(take)
            .Select(x => new SearchImageSummary(
                x.image.ImageId,
                x.image.AccountId,
                x.image.CompanyId,
                x.company.Name,
                x.image.FileName,
                x.image.ContentType,
                x.image.FileSizeBytes,
                x.image.ObjectKey,
                x.image.InputText,
                x.image.MetadataJson,
                x.image.UploadedByUserId,
                x.image.UploadedUtc,
                x.image.UpdatedUtc))
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> UpdateImageMetadataAsync(UpdateImageMetadataRequest request, CancellationToken cancellationToken = default)
    {
        var actor = await GetActorAsync(request.AccountId, request.ActorId, cancellationToken);

        var image = await dbContext.Images
            .SingleOrDefaultAsync(x => x.ImageId == request.ImageId && x.AccountId == request.AccountId, cancellationToken);

        if (image is null)
        {
            return false;
        }

        await EnsureWriteAccessAsync(request.AccountId, image.CompanyId, image.UploadedByUserId, actor, cancellationToken);

        image.InputText = request.Notes;
        if (request.MetadataJson is not null)
        {
            image.MetadataJson = request.MetadataJson;
        }

        image.UpdatedUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);

        return true;
    }

    public async Task<EditedImageIntentResponse> CreateEditedImageIntentAsync(CreateEditedImageIntentRequest request, CancellationToken cancellationToken = default)
    {
        ValidateUpload(request.FileName, request.ContentType, request.FileSizeBytes);

        var actor = await GetActorAsync(request.AccountId, request.ActorId, cancellationToken);
        var image = await GetImageWithCompanyNameAsync(request.AccountId, request.ImageId, cancellationToken);

        await EnsureWriteAccessAsync(request.AccountId, image.CompanyId, image.UploadedByUserId, actor, cancellationToken);

        var intent = await fileStorageService.CreateUploadUrlAsync(
            request.AccountId,
            image.CompanyId,
            request.FileName,
            request.ContentType,
            cancellationToken);

        return new EditedImageIntentResponse(
            intent.StorageProvider,
            intent.BucketName,
            intent.ObjectKey,
            intent.UploadUrl,
            intent.ExpiresUtc,
            MaxFileSizeBytes,
            image.ObjectKey);
    }

    public async Task<SearchImageSummary?> FinalizeEditedImageAsync(FinalizeEditedImageRequest request, CancellationToken cancellationToken = default)
    {
        ValidateUpload(request.FileName, request.ContentType, request.FileSizeBytes);

        var actor = await GetActorAsync(request.AccountId, request.ActorId, cancellationToken);

        var image = await dbContext.Images
            .SingleOrDefaultAsync(x => x.ImageId == request.ImageId && x.AccountId == request.AccountId, cancellationToken);

        if (image is null)
        {
            return null;
        }

        await EnsureWriteAccessAsync(request.AccountId, image.CompanyId, image.UploadedByUserId, actor, cancellationToken);

        if (string.Equals(image.ObjectKey, request.ObjectKey, StringComparison.Ordinal))
        {
            return await GetImageSummaryAsync(request.AccountId, image.ImageId, cancellationToken);
        }

        var now = DateTimeOffset.UtcNow;
        var previousObjectKey = image.ObjectKey;

        image.SourceType = ImageSourceType.Edited;
        image.FileName = request.FileName;
        image.ContentType = request.ContentType;
        image.FileSizeBytes = request.FileSizeBytes;
        image.ObjectKey = request.ObjectKey;
        image.UpdatedUtc = now;

        dbContext.ImageRevisions.Add(new ImageRevision
        {
            ImageId = image.ImageId,
            AccountId = request.AccountId,
            EditedByUserId = actor.Id,
            PreviousObjectKey = previousObjectKey,
            NewObjectKey = request.ObjectKey,
            RevisionNotes = request.RevisionNotes,
            CreatedUtc = now
        });

        await dbContext.SaveChangesAsync(cancellationToken);

        return await GetImageSummaryAsync(request.AccountId, image.ImageId, cancellationToken);
    }

    private static void ValidateUpload(string fileName, string contentType, long fileSizeBytes)
    {
        if (string.IsNullOrWhiteSpace(fileName) || fileName.Length > 260)
        {
            throw new ArgumentException("File name is required and must be 260 characters or fewer.", nameof(fileName));
        }

        if (!AllowedContentTypes.Contains(contentType))
        {
            throw new ArgumentException("Unsupported file type.", nameof(contentType));
        }

        if (fileSizeBytes <= 0 || fileSizeBytes > MaxFileSizeBytes)
        {
            throw new ArgumentException("File size must be greater than zero and no more than 5 MB.", nameof(fileSizeBytes));
        }
    }

    private async Task<Infrastructure.Identity.ApplicationUser> GetActorAsync(long accountId, string actorId, CancellationToken cancellationToken)
    {
        var actor = await dbContext.Users
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == actorId && x.AccountId == accountId && x.IsActive, cancellationToken);

        if (actor is null)
        {
            throw new UnauthorizedAccessException($"User {actorId} is not valid for account {accountId}.");
        }

        return actor;
    }

    private async Task<ImageWithCompanyName> GetImageWithCompanyNameAsync(long accountId, long imageId, CancellationToken cancellationToken)
    {
        var image = await dbContext.Images
            .AsNoTracking()
            .Where(x => x.ImageId == imageId && x.AccountId == accountId)
            .Join(
                dbContext.Companies.AsNoTracking(),
                image => image.CompanyId,
                company => company.CompanyId,
                (image, company) => new ImageWithCompanyName(image, company.Name))
            .SingleOrDefaultAsync(cancellationToken);

        if (image is null)
        {
            throw new InvalidOperationException($"Image {imageId} for account {accountId} was not found.");
        }

        return image;
    }

    private async Task<SearchImageSummary?> GetImageSummaryAsync(long accountId, long imageId, CancellationToken cancellationToken)
    {
        return await dbContext.Images
            .AsNoTracking()
            .Where(x => x.AccountId == accountId && x.ImageId == imageId)
            .Join(
                dbContext.Companies.AsNoTracking(),
                image => image.CompanyId,
                company => company.CompanyId,
                (image, company) => new SearchImageSummary(
                    image.ImageId,
                    image.AccountId,
                    image.CompanyId,
                    company.Name,
                    image.FileName,
                    image.ContentType,
                    image.FileSizeBytes,
                    image.ObjectKey,
                    image.InputText,
                    image.MetadataJson,
                    image.UploadedByUserId,
                    image.UploadedUtc,
                    image.UpdatedUtc))
            .SingleOrDefaultAsync(cancellationToken);
    }

    private async Task<AccessContext> BuildAccessContextAsync(long accountId, Infrastructure.Identity.ApplicationUser actor, CancellationToken cancellationToken)
    {
        if (actor.RoleType == RoleType.Client)
        {
            var companyIds = await dbContext.ClientCompanyMemberships
                .AsNoTracking()
                .Where(x => x.AccountId == accountId && x.ClientUserId == actor.Id)
                .Select(x => x.CompanyId)
                .ToListAsync(cancellationToken);

            return new AccessContext(companyIds, companyIds);
        }

        var scopes = await dbContext.UserPermissionScopes
            .AsNoTracking()
            .Where(x =>
                x.AccountId == accountId &&
                x.UserId == actor.Id &&
                x.ScopeType == PermissionScopeType.Company &&
                x.ScopeCompanyId != null)
            .ToListAsync(cancellationToken);

        var readableCompanyIds = scopes
            .Where(x => x.CanRead || x.CanWrite || x.IsAdministrator)
            .Select(x => x.ScopeCompanyId!.Value)
            .Distinct()
            .ToList();

        var writableCompanyIds = scopes
            .Where(x => x.CanWrite || x.IsAdministrator)
            .Select(x => x.ScopeCompanyId!.Value)
            .Distinct()
            .ToList();

        return new AccessContext(readableCompanyIds, writableCompanyIds);
    }

    private async Task EnsureWriteAccessAsync(
        long accountId,
        long companyId,
        string uploadedByUserId,
        Infrastructure.Identity.ApplicationUser actor,
        CancellationToken cancellationToken)
    {
        if (actor.RoleType == RoleType.Client)
        {
            var isCompanyMember = await dbContext.ClientCompanyMemberships
                .AsNoTracking()
                .AnyAsync(x => x.AccountId == accountId && x.ClientUserId == actor.Id && x.CompanyId == companyId, cancellationToken);

            if (!isCompanyMember)
            {
                throw new UnauthorizedAccessException($"Client {actor.Id} is not assigned to company {companyId}.");
            }

            if (uploadedByUserId == actor.Id)
            {
                return;
            }

            var hasScopeWrite = await dbContext.UserPermissionScopes
                .AsNoTracking()
                .AnyAsync(x =>
                    x.AccountId == accountId &&
                    x.UserId == actor.Id &&
                    x.ScopeType == PermissionScopeType.Company &&
                    x.ScopeCompanyId == companyId &&
                    (x.CanWrite || x.IsAdministrator), cancellationToken);

            if (!hasScopeWrite)
            {
                throw new UnauthorizedAccessException($"Client {actor.Id} does not have write access to this image.");
            }

            return;
        }

        var hasWrite = await dbContext.UserPermissionScopes
            .AsNoTracking()
            .AnyAsync(x =>
                x.AccountId == accountId &&
                x.UserId == actor.Id &&
                x.ScopeType == PermissionScopeType.Company &&
                x.ScopeCompanyId == companyId &&
                (x.CanWrite || x.IsAdministrator), cancellationToken);

        if (!hasWrite)
        {
            throw new UnauthorizedAccessException($"User {actor.Id} does not have write access to company {companyId} in account {accountId}.");
        }
    }

    private sealed record AccessContext(IReadOnlyCollection<long> ReadableCompanyIds, IReadOnlyCollection<long> WritableCompanyIds);

    private sealed record ImageWithCompanyName(Image Image, string CompanyName)
    {
        public long CompanyId => Image.CompanyId;
        public string UploadedByUserId => Image.UploadedByUserId;
        public string ObjectKey => Image.ObjectKey;
    }
}
