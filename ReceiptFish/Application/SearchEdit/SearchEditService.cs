using Microsoft.EntityFrameworkCore;
using ReceiptFish.Web.Application.Abstractions;
using ReceiptFish.Web.Application.Uploads;
using ReceiptFish.Web.Infrastructure.Persistence.Entities;
using ReceiptFish.Web.Infrastructure.Persistence.Enums;

namespace ReceiptFish.Web.Application.SearchEdit;

public sealed class SearchEditService(IApplicationDbContext dbContext, IFileStorageService fileStorageService) : ISearchEditService
{
    private const long MaxFileSizeBytes = UploadsService.MaxFileSizeBytes;

    private static readonly HashSet<string> AllowedContentTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "application/pdf",
        "image/jpeg",
        "image/png",
        "application/vnd.openxmlformats-officedocument.wordprocessingml.document"
    };

    public async Task<IReadOnlyList<ImageSearchResult>> SearchImagesAsync(SearchImagesRequest request, CancellationToken cancellationToken = default)
    {
        var actor = await GetActorAsync(request.AccountId, request.ActorId, cancellationToken);
        var readableCompanyIds = await GetReadableCompanyIdsAsync(actor, request.AccountId, cancellationToken);

        IQueryable<Image> query = dbContext.Images
            .AsNoTracking()
            .Where(x => x.AccountId == request.AccountId);

        if (request.CompanyId.HasValue)
        {
            if (!readableCompanyIds.Contains(request.CompanyId.Value))
            {
                throw new UnauthorizedAccessException("The actor does not have read access to the selected company.");
            }

            query = query.Where(x => x.CompanyId == request.CompanyId.Value);
        }
        else
        {
            query = query.Where(x => readableCompanyIds.Contains(x.CompanyId));
        }

        if (!string.IsNullOrWhiteSpace(request.SearchText))
        {
            var term = request.SearchText.Trim();
            query = query.Where(x =>
                x.FileName.Contains(term) ||
                x.InputText.Contains(term));
        }

        var items = await query
            .OrderByDescending(x => x.UploadedUtc)
            .Take(200)
            .ToListAsync(cancellationToken);

        return items.Select(ToResult).ToList();
    }

    public async Task<ImageSearchResult?> GetImageAsync(long accountId, long imageId, string actorId, CancellationToken cancellationToken = default)
    {
        var actor = await GetActorAsync(accountId, actorId, cancellationToken);
        var readableCompanyIds = await GetReadableCompanyIdsAsync(actor, accountId, cancellationToken);

        var image = await dbContext.Images
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.AccountId == accountId && x.ImageId == imageId, cancellationToken);

        if (image is null)
        {
            return null;
        }

        if (!readableCompanyIds.Contains(image.CompanyId))
        {
            throw new UnauthorizedAccessException("The actor does not have read access to this image.");
        }

        return ToResult(image);
    }

    public async Task<bool> UpdateImageMetadataAsync(UpdateImageMetadataRequest request, CancellationToken cancellationToken = default)
    {
        var actor = await GetActorAsync(request.AccountId, request.ActorId, cancellationToken);
        var writableCompanyIds = await GetWritableCompanyIdsAsync(actor, request.AccountId, cancellationToken);

        var image = await dbContext.Images
            .SingleOrDefaultAsync(x => x.AccountId == request.AccountId && x.ImageId == request.ImageId, cancellationToken);

        if (image is null)
        {
            return false;
        }

        if (!writableCompanyIds.Contains(image.CompanyId))
        {
            throw new UnauthorizedAccessException("The actor does not have write access to this image.");
        }

        image.InputText = request.InputText ?? string.Empty;
        image.MetadataJson = request.MetadataJson ?? "{}";
        image.UpdatedUtc = DateTimeOffset.UtcNow;

        await dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<EditedImageIntentResponse> CreateEditedImageIntentAsync(CreateEditedImageIntentRequest request, CancellationToken cancellationToken = default)
    {
        ValidateEditedUpload(request.FileName, request.ContentType, request.FileSizeBytes);

        var actor = await GetActorAsync(request.AccountId, request.ActorId, cancellationToken);
        var writableCompanyIds = await GetWritableCompanyIdsAsync(actor, request.AccountId, cancellationToken);

        var image = await dbContext.Images
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.AccountId == request.AccountId && x.ImageId == request.ImageId, cancellationToken);

        if (image is null)
        {
            throw new InvalidOperationException($"Image {request.ImageId} was not found.");
        }

        if (!writableCompanyIds.Contains(image.CompanyId))
        {
            throw new UnauthorizedAccessException("The actor does not have write access to this image.");
        }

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
            MaxFileSizeBytes);
    }

    public async Task<ImageSearchResult?> FinalizeEditedImageAsync(FinalizeEditedImageRequest request, CancellationToken cancellationToken = default)
    {
        ValidateEditedUpload(request.FileName, request.ContentType, request.FileSizeBytes);

        var actor = await GetActorAsync(request.AccountId, request.ActorId, cancellationToken);
        var writableCompanyIds = await GetWritableCompanyIdsAsync(actor, request.AccountId, cancellationToken);

        var source = await dbContext.Images
            .SingleOrDefaultAsync(x => x.AccountId == request.AccountId && x.ImageId == request.ImageId, cancellationToken);

        if (source is null)
        {
            return null;
        }

        if (!writableCompanyIds.Contains(source.CompanyId))
        {
            throw new UnauthorizedAccessException("The actor does not have write access to this image.");
        }

        var existingEdited = await dbContext.Images
            .AsNoTracking()
            .SingleOrDefaultAsync(x =>
                x.AccountId == request.AccountId &&
                x.CompanyId == source.CompanyId &&
                x.UploadedByUserId == request.ActorId &&
                x.ObjectKey == request.ObjectKey,
                cancellationToken);

        if (existingEdited is not null)
        {
            return ToResult(existingEdited);
        }

        var now = DateTimeOffset.UtcNow;

        var edited = new Image
        {
            AccountId = source.AccountId,
            CompanyId = source.CompanyId,
            UploadedByUserId = request.ActorId,
            SourceType = ImageSourceType.Edited,
            FileName = request.FileName,
            ContentType = request.ContentType,
            FileSizeBytes = request.FileSizeBytes,
            StorageProvider = source.StorageProvider,
            ObjectKey = request.ObjectKey,
            BucketName = source.BucketName,
            InputText = source.InputText,
            MetadataJson = source.MetadataJson,
            UploadedUtc = now,
            CreatedUtc = now,
            UpdatedUtc = now
        };

        dbContext.Images.Add(edited);
        await dbContext.SaveChangesAsync(cancellationToken);

        dbContext.ImageRevisions.Add(new ImageRevision
        {
            ImageId = source.ImageId,
            AccountId = source.AccountId,
            EditedByUserId = request.ActorId,
            PreviousObjectKey = source.ObjectKey,
            NewObjectKey = request.ObjectKey,
            RevisionNotes = request.RevisionNotes,
            CreatedUtc = now
        });

        dbContext.ImageAccessRules.Add(new ImageAccessRule
        {
            AccountId = source.AccountId,
            ImageId = edited.ImageId,
            UserId = request.ActorId,
            CanRead = true,
            CanWrite = true,
            CanDelete = true,
            GrantedByUserId = request.ActorId,
            CreatedUtc = now
        });

        await dbContext.SaveChangesAsync(cancellationToken);

        return ToResult(edited);
    }

    private static void ValidateEditedUpload(string fileName, string contentType, long fileSizeBytes)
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
            throw new ArgumentException("File size must be greater than zero and no more than 10 MB.", nameof(fileSizeBytes));
        }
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

    private async Task<HashSet<long>> GetWritableCompanyIdsAsync(Infrastructure.Identity.ApplicationUser actor, long accountId, CancellationToken cancellationToken)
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
                (x.CanWrite || x.IsAdministrator))
            .Select(x => x.ScopeCompanyId!.Value)
            .ToHashSetAsync(cancellationToken);
    }

    private static ImageSearchResult ToResult(Image x)
    {
        return new ImageSearchResult(
            x.ImageId,
            x.AccountId,
            x.CompanyId,
            x.FileName,
            x.ContentType,
            x.FileSizeBytes,
            x.StorageProvider,
            x.ObjectKey,
            x.InputText,
            x.MetadataJson,
            x.UploadedUtc,
            x.UpdatedUtc,
            x.SourceType.ToString());
    }
}
