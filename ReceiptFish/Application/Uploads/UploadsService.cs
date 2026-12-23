using Microsoft.EntityFrameworkCore;
using ReceiptFish.Web.Application.Abstractions;
using ReceiptFish.Web.Infrastructure.Persistence.Entities;
using ReceiptFish.Web.Infrastructure.Persistence.Enums;

namespace ReceiptFish.Web.Application.Uploads;

public sealed class UploadsService(IApplicationDbContext dbContext, IVerifiedFileStorageService fileStorageService) : IUploadsService
{
    public const int MaxFileSizeBytes = 10 * 1024 * 1024;

    private static readonly HashSet<string> AllowedContentTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "application/pdf",
        "image/jpeg",
        "image/png",
        "application/vnd.openxmlformats-officedocument.wordprocessingml.document"
    };

    public async Task<UploadIntentResponse> CreateUploadIntentAsync(CreateUploadIntentRequest request, CancellationToken cancellationToken = default)
    {
        ValidateUpload(request.FileName, request.ContentType, request.FileSizeBytes);
        await ValidateUploadAccessAsync(request.AccountId, request.CompanyId, request.ActorId, cancellationToken);

        var result = await fileStorageService.CreateUploadUrlAsync(
            request.AccountId,
            request.CompanyId,
            request.FileName,
            request.ContentType,
            cancellationToken);

        dbContext.UploadIntents.Add(new UploadIntent
        {
            UploadIntentId = Guid.NewGuid(),
            AccountId = request.AccountId,
            CompanyId = request.CompanyId,
            ActorUserId = request.ActorId,
            FileName = request.FileName,
            ContentType = request.ContentType,
            FileSizeBytes = request.FileSizeBytes,
            Notes = request.Notes ?? string.Empty,
            StorageProvider = result.StorageProvider,
            BucketName = result.BucketName,
            ObjectKey = result.ObjectKey,
            ExpiresUtc = result.ExpiresUtc
        });
        await dbContext.SaveChangesAsync(cancellationToken);

        return new UploadIntentResponse(
            result.StorageProvider,
            result.BucketName,
            result.ObjectKey,
            result.UploadUrl,
            result.ExpiresUtc,
            MaxFileSizeBytes);
    }

    public async Task<UploadSummary?> FinalizeUploadAsync(FinalizeUploadRequest request, CancellationToken cancellationToken = default)
    {
        ValidateUpload(request.FileName, request.ContentType, request.FileSizeBytes);
        await ValidateUploadAccessAsync(request.AccountId, request.CompanyId, request.ActorId, cancellationToken);

        var intent = await dbContext.UploadIntents.SingleOrDefaultAsync(x => x.ObjectKey == request.ObjectKey, cancellationToken);
        if (intent is null || intent.AccountId != request.AccountId || intent.CompanyId != request.CompanyId || intent.ActorUserId != request.ActorId)
        {
            throw new UnauthorizedAccessException("The upload intent is invalid for this user.");
        }

        if (intent.FileName != request.FileName || intent.ContentType != request.ContentType ||
            intent.FileSizeBytes != request.FileSizeBytes || intent.Notes != (request.Notes ?? string.Empty))
        {
            throw new ArgumentException("The upload details do not match the upload intent.");
        }

        if (intent.CompletedImageId is not null)
        {
            var existing = await dbContext.Images.AsNoTracking().SingleAsync(x => x.ImageId == intent.CompletedImageId, cancellationToken);
            return ToSummary(existing, CalculateUploadPoints(existing.FileSizeBytes));
        }

        var now = DateTimeOffset.UtcNow;
        if (intent.ExpiresUtc <= now)
        {
            throw new InvalidOperationException("The upload intent has expired.");
        }

        var stored = await fileStorageService.GetStoredObjectAsync(intent.ObjectKey, cancellationToken);
        if (stored is null || stored.StorageProvider != intent.StorageProvider || stored.BucketName != intent.BucketName ||
            stored.ObjectKey != intent.ObjectKey || stored.FileSizeBytes != intent.FileSizeBytes ||
            !string.Equals(stored.ContentType, intent.ContentType, StringComparison.OrdinalIgnoreCase) ||
            string.IsNullOrWhiteSpace(stored.VersionId) || stored.VersionId == "null")
        {
            throw new InvalidOperationException("The uploaded file could not be verified.");
        }

        var image = new Image
        {
            AccountId = intent.AccountId,
            CompanyId = intent.CompanyId,
            UploadedByUserId = intent.ActorUserId,
            SourceType = ImageSourceType.WebUpload,
            FileName = intent.FileName,
            ContentType = stored.ContentType,
            FileSizeBytes = stored.FileSizeBytes,
            StorageProvider = stored.StorageProvider,
            ObjectKey = stored.ObjectKey,
            BucketName = stored.BucketName,
            StorageVersionId = stored.VersionId,
            InputText = intent.Notes,
            MetadataJson = "{}",
            UploadedUtc = now,
            CreatedUtc = now,
            UpdatedUtc = now
        };

        dbContext.Images.Add(image);
        intent.CompletedImage = image;
        dbContext.ImageAccessRules.Add(new ImageAccessRule
        {
            AccountId = intent.AccountId,
            Image = image,
            UserId = intent.ActorUserId,
            CanRead = true,
            CanWrite = true,
            CanDelete = true,
            GrantedByUserId = intent.ActorUserId,
            CreatedUtc = now
        });

        var points = CalculateUploadPoints(stored.FileSizeBytes);
        await AddMonthlyPointsAsync(intent.AccountId, points, now, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);

        return ToSummary(image, points);
    }

    public async Task<IReadOnlyList<UploadSummary>> ListRecentUploadsAsync(long accountId, long? companyId, string actorId, CancellationToken cancellationToken = default)
    {
        var actor = await ValidateListAccessAsync(accountId, companyId, actorId, cancellationToken);

        var query = dbContext.Images
            .AsNoTracking()
            .Where(x => x.AccountId == accountId);

        if (companyId.HasValue)
        {
            query = query.Where(x => x.CompanyId == companyId.Value);
        }
        else if (actor.RoleType == RoleType.Client)
        {
            query = query.Where(x => dbContext.ClientCompanyMemberships.Any(m =>
                m.AccountId == accountId && m.ClientUserId == actorId && m.CompanyId == x.CompanyId));
        }
        else
        {
            query = query.Where(x => dbContext.UserPermissionScopes.Any(s =>
                s.AccountId == accountId && s.UserId == actorId && s.ScopeType == PermissionScopeType.Company &&
                s.ScopeCompanyId == x.CompanyId && (s.CanRead || s.IsAdministrator)));
        }

        var items = await query
            .OrderByDescending(x => x.UploadedUtc)
            .Take(100)
            .ToListAsync(cancellationToken);

        return items
            .Select(x => ToSummary(x, CalculateUploadPoints(x.FileSizeBytes)))
            .ToList();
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
            throw new ArgumentException("File size must be greater than zero and no more than 10 MB.", nameof(fileSizeBytes));
        }
    }

    private async Task ValidateUploadAccessAsync(long accountId, long companyId, string actorId, CancellationToken cancellationToken)
    {
        var actor = await dbContext.Users
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == actorId && x.AccountId == accountId && x.IsActive, cancellationToken);

        if (actor is null)
        {
            throw new UnauthorizedAccessException("The upload actor is invalid or inactive.");
        }

        var company = await dbContext.Companies
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.CompanyId == companyId && x.AccountId == accountId && x.IsActive, cancellationToken);

        if (company is null)
        {
            throw new InvalidOperationException("The selected company was not found for this account.");
        }

        if (actor.RoleType == RoleType.Client)
        {
            var member = await dbContext.ClientCompanyMemberships
                .AsNoTracking()
                .AnyAsync(x => x.AccountId == accountId && x.CompanyId == companyId && x.ClientUserId == actorId, cancellationToken);

            if (!member)
            {
                throw new UnauthorizedAccessException("The client is not assigned to the selected company.");
            }

            return;
        }

        var canWrite = await dbContext.UserPermissionScopes
            .AsNoTracking()
            .AnyAsync(x =>
                x.AccountId == accountId &&
                x.UserId == actorId &&
                x.ScopeType == PermissionScopeType.Company &&
                x.ScopeCompanyId == companyId &&
                (x.CanWrite || x.IsAdministrator), cancellationToken);

        if (!canWrite)
        {
            throw new UnauthorizedAccessException("The accountant does not have write access to the selected company.");
        }
    }

    private async Task<Infrastructure.Identity.ApplicationUser> ValidateListAccessAsync(long accountId, long? companyId, string actorId, CancellationToken cancellationToken)
    {
        var actor = await dbContext.Users
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == actorId && x.AccountId == accountId && x.IsActive, cancellationToken);

        if (actor is null)
        {
            throw new UnauthorizedAccessException("The upload actor is invalid or inactive.");
        }

        if (companyId.HasValue)
        {
            await ValidateListCompanyAccessAsync(actor, accountId, companyId.Value, cancellationToken);
        }

        return actor;
    }

    private async Task ValidateListCompanyAccessAsync(Infrastructure.Identity.ApplicationUser actor, long accountId, long companyId, CancellationToken cancellationToken)
    {
        if (actor.RoleType == RoleType.Client)
        {
            var member = await dbContext.ClientCompanyMemberships
                .AsNoTracking()
                .AnyAsync(x => x.AccountId == accountId && x.CompanyId == companyId && x.ClientUserId == actor.Id, cancellationToken);

            if (!member)
            {
                throw new UnauthorizedAccessException("The client is not assigned to the selected company.");
            }

            return;
        }

        var canRead = await dbContext.UserPermissionScopes
            .AsNoTracking()
            .AnyAsync(x =>
                x.AccountId == accountId &&
                x.UserId == actor.Id &&
                x.ScopeType == PermissionScopeType.Company &&
                x.ScopeCompanyId == companyId &&
                (x.CanRead || x.IsAdministrator), cancellationToken);

        if (!canRead)
        {
            throw new UnauthorizedAccessException("The accountant does not have read access to the selected company.");
        }
    }

    private async Task AddMonthlyPointsAsync(long accountId, int points, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var yearMonth = now.ToString("yyyy-MM");
        var monthly = await dbContext.UploadPointsMonthlies
            .SingleOrDefaultAsync(x => x.AccountId == accountId && x.YearMonth == yearMonth, cancellationToken);

        if (monthly is null)
        {
            dbContext.UploadPointsMonthlies.Add(new UploadPointsMonthly
            {
                AccountId = accountId,
                YearMonth = yearMonth,
                PointsTotal = points,
                CreatedUtc = now,
                UpdatedUtc = now
            });
        }
        else
        {
            monthly.PointsTotal += points;
            monthly.UpdatedUtc = now;
        }
    }

    private static int CalculateUploadPoints(long sizeBytes)
    {
        if (sizeBytes < 1024 * 1024)
        {
            return 1;
        }

        return (int)Math.Ceiling(sizeBytes / (double)(1024 * 1024));
    }

    private static UploadSummary ToSummary(Image image, int points)
    {
        return new UploadSummary(
            image.ImageId,
            image.AccountId,
            image.CompanyId,
            image.FileName,
            image.ContentType,
            image.FileSizeBytes,
            image.StorageProvider,
            image.BucketName,
            image.ObjectKey,
            image.StorageVersionId,
            image.InputText,
            points,
            image.UploadedUtc);
    }
}
