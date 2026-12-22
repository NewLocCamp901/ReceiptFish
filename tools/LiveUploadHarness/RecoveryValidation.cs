using System.Text;
using ReceiptFish.Web.Infrastructure.Identity;
using ReceiptFish.Web.Infrastructure.Persistence.Entities;
using ReceiptFish.Web.Infrastructure.Persistence.Enums;

namespace ReceiptFish.LiveUploadHarness;

public sealed record RecoverySnapshot(
    IReadOnlyList<Account> Accounts,
    IReadOnlyList<Company> Companies,
    IReadOnlyList<ApplicationUser> Users,
    IReadOnlyList<UserPermissionScope> Scopes,
    IReadOnlyList<UploadIntent> Intents,
    IReadOnlyList<Image> Images,
    IReadOnlyList<ImageAccessRule> Rules,
    IReadOnlyList<UploadPointsMonthly> Points,
    bool HasOtherData);

public sealed record RecoveryPlan(UploadIntent MissingIntent, Image Image);

public static class RecoveryValidation
{
    public static bool IsRunId(string runId) => Guid.TryParseExact(runId, "N", out var parsed) && parsed.ToString("N") == runId;

    public static byte[] TestBytes(string runId) => Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+/a9sAAAAASUVORK5CYII=")
        .Concat(Encoding.ASCII.GetBytes(runId)).ToArray();

    public static RecoveryPlan Validate(string runId, string bucket, RecoverySnapshot snapshot, DateTimeOffset now)
    {
        if (!IsRunId(runId) || string.IsNullOrWhiteSpace(bucket) || snapshot.HasOtherData ||
            snapshot.Accounts.Count != 1 || snapshot.Companies.Count != 1 || snapshot.Users.Count != 1 ||
            snapshot.Scopes.Count != 1 || snapshot.Intents.Count != 2 || snapshot.Images.Count != 1 ||
            snapshot.Rules.Count != 1 || snapshot.Points.Count != 1)
            throw new InvalidOperationException("The retained database does not match the isolated test shape.");

        var account = snapshot.Accounts[0];
        var company = snapshot.Companies[0];
        var user = snapshot.Users[0];
        var scope = snapshot.Scopes[0];
        var image = snapshot.Images[0];
        var rule = snapshot.Rules[0];
        var points = snapshot.Points[0];
        var fileName = $"receiptfish-live-{runId}.png";
        var expectedSize = TestBytes(runId).Length;
        var prefix = $"accounts/{account.AccountId}/companies/{company.CompanyId}/web/";
        if (account.AccountId <= 0 || account.Name != "Live upload test" || account.FirmName != "Test" ||
            company.CompanyId <= 0 || company.AccountId != account.AccountId || company.Name != "Live upload test" ||
            user.AccountId != account.AccountId || user.Email != $"{runId}@receiptfish.invalid" ||
            user.UserName != user.Email || user.RoleType != RoleType.Accountant ||
            scope.AccountId != account.AccountId || scope.UserId != user.Id ||
            scope.ScopeType != PermissionScopeType.Company || scope.ScopeCompanyId != company.CompanyId || !scope.IsAdministrator ||
            points.AccountId != account.AccountId || points.PointsTotal != 1)
            throw new InvalidOperationException("The retained database identity does not match the test run.");

        foreach (var intent in snapshot.Intents)
        {
            if (intent.AccountId != account.AccountId || intent.CompanyId != company.CompanyId || intent.ActorUserId != user.Id ||
                intent.FileName != fileName || intent.Notes != runId || intent.ContentType != "image/png" ||
                intent.FileSizeBytes != expectedSize || intent.BucketName != bucket || intent.StorageProvider != "BackblazeB2" ||
                !intent.ObjectKey.StartsWith(prefix, StringComparison.Ordinal) || !IsRunId(intent.ObjectKey[prefix.Length..]) ||
                intent.ExpiresUtc > now.AddSeconds(-30))
                throw new InvalidOperationException("An upload intent is unexpected or has not expired.");
        }
        if (snapshot.Intents.Select(x => x.ObjectKey).Distinct(StringComparer.Ordinal).Count() != 2)
            throw new InvalidOperationException("Test upload keys are not distinct.");
        var missing = snapshot.Intents.Where(x => x.CompletedImageId is null).ToList();
        var completed = snapshot.Intents.Where(x => x.CompletedImageId is not null).ToList();
        if (missing.Count != 1 || completed.Count != 1 || completed[0].CompletedImageId != image.ImageId ||
            image.AccountId != account.AccountId || image.CompanyId != company.CompanyId || image.UploadedByUserId != user.Id ||
            image.SourceType != ImageSourceType.WebUpload || image.FileName != fileName || image.InputText != runId ||
            image.ContentType != "image/png" || image.FileSizeBytes != expectedSize || image.BucketName != bucket ||
            image.StorageProvider != "BackblazeB2" || image.ObjectKey != completed[0].ObjectKey ||
            string.IsNullOrWhiteSpace(image.StorageVersionId) || image.StorageVersionId == "null" ||
            rule.ImageId != image.ImageId || rule.AccountId != account.AccountId || rule.UserId != user.Id || rule.GrantedByUserId != user.Id)
            throw new InvalidOperationException("The image or access rule does not match the test upload.");

        return new RecoveryPlan(missing[0], image);
    }
}
