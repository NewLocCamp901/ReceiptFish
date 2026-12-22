using ReceiptFish.Web.Infrastructure.Identity;
using ReceiptFish.Web.Infrastructure.Persistence.Entities;
using ReceiptFish.Web.Infrastructure.Persistence.Enums;
using Xunit;

namespace ReceiptFish.LiveUploadHarness.Tests;

public sealed class RecoveryValidationTests
{
    private const string RunId = "dde8eb8d7a85484495d380bceb7715a2";
    private const string Bucket = "test-bucket";
    private static readonly DateTimeOffset Now = DateTimeOffset.Parse("2026-01-01T00:00:00Z");

    [Fact]
    public void Validate_AcceptsOnlyTheMatchingExpiredTestRun()
    {
        var snapshot = CreateSnapshot();

        var result = RecoveryValidation.Validate(RunId, Bucket, snapshot, Now);

        Assert.Equal(snapshot.Intents[0].ObjectKey, result.MissingIntent.ObjectKey);
        Assert.Equal(snapshot.Images[0].ImageId, result.Image.ImageId);
    }

    [Theory]
    [InlineData("other-data")]
    [InlineData("extra-account")]
    [InlineData("wrong-user")]
    [InlineData("wrong-scope")]
    [InlineData("wrong-bucket")]
    [InlineData("unexpired")]
    [InlineData("wrong-key")]
    [InlineData("wrong-notes")]
    [InlineData("wrong-size")]
    [InlineData("duplicate-key")]
    [InlineData("missing-version")]
    [InlineData("wrong-image")]
    [InlineData("wrong-rule")]
    [InlineData("wrong-points")]
    public void Validate_RejectsAmbiguousOrUnrelatedData(string mutation)
    {
        var snapshot = CreateSnapshot();
        switch (mutation)
        {
            case "other-data": snapshot = snapshot with { HasOtherData = true }; break;
            case "extra-account": snapshot = snapshot with { Accounts = [snapshot.Accounts[0], new Account()] }; break;
            case "wrong-user": snapshot.Users[0].Email = "other@example.invalid"; break;
            case "wrong-scope": snapshot.Scopes[0].ScopeCompanyId = 99; break;
            case "wrong-bucket": snapshot.Intents[0].BucketName = "another-bucket"; break;
            case "unexpired": snapshot.Intents[0].ExpiresUtc = Now; break;
            case "wrong-key": snapshot.Intents[0].ObjectKey = "other/key"; break;
            case "wrong-notes": snapshot.Intents[0].Notes = "unrelated"; break;
            case "wrong-size": snapshot.Intents[0].FileSizeBytes++; break;
            case "duplicate-key": snapshot.Intents[0].ObjectKey = snapshot.Intents[1].ObjectKey; break;
            case "missing-version": snapshot.Images[0].StorageVersionId = "null"; break;
            case "wrong-image": snapshot.Images[0].ObjectKey = snapshot.Intents[0].ObjectKey; break;
            case "wrong-rule": snapshot.Rules[0].UserId = "other"; break;
            case "wrong-points": snapshot.Points[0].PointsTotal = 2; break;
        }

        Assert.Throws<InvalidOperationException>(() => RecoveryValidation.Validate(RunId, Bucket, snapshot, Now));
    }

    [Theory]
    [InlineData("../other-database")]
    [InlineData("DDE8EB8D7A85484495D380BCEB7715A2")]
    [InlineData("")]
    public void IsRunId_RejectsUnsafeDatabaseNames(string value) => Assert.False(RecoveryValidation.IsRunId(value));

    private static RecoverySnapshot CreateSnapshot()
    {
        const string userId = "test-user";
        var fileName = $"receiptfish-live-{RunId}.png";
        var size = RecoveryValidation.TestBytes(RunId).Length;
        const string prefix = "accounts/1/companies/2/web/";
        var missing = new UploadIntent
        {
            AccountId = 1, CompanyId = 2, ActorUserId = userId, FileName = fileName, Notes = RunId,
            ContentType = "image/png", FileSizeBytes = size, BucketName = Bucket, StorageProvider = "BackblazeB2",
            ObjectKey = prefix + "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa", ExpiresUtc = Now.AddMinutes(-1)
        };
        var completed = new UploadIntent
        {
            AccountId = 1, CompanyId = 2, ActorUserId = userId, FileName = fileName, Notes = RunId,
            ContentType = "image/png", FileSizeBytes = size, BucketName = Bucket, StorageProvider = "BackblazeB2",
            ObjectKey = prefix + "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb", ExpiresUtc = Now.AddMinutes(-1), CompletedImageId = 3
        };
        return new RecoverySnapshot(
            [new Account { AccountId = 1, Name = "Live upload test", FirmName = "Test" }],
            [new Company { CompanyId = 2, AccountId = 1, Name = "Live upload test" }],
            [new ApplicationUser { Id = userId, AccountId = 1, Email = $"{RunId}@receiptfish.invalid", UserName = $"{RunId}@receiptfish.invalid", RoleType = RoleType.Accountant }],
            [new UserPermissionScope { AccountId = 1, UserId = userId, ScopeType = PermissionScopeType.Company, ScopeCompanyId = 2, IsAdministrator = true }],
            [missing, completed],
            [new Image { ImageId = 3, AccountId = 1, CompanyId = 2, UploadedByUserId = userId, SourceType = ImageSourceType.WebUpload, FileName = fileName, InputText = RunId, ContentType = "image/png", FileSizeBytes = size, BucketName = Bucket, StorageProvider = "BackblazeB2", ObjectKey = completed.ObjectKey, StorageVersionId = "version" }],
            [new ImageAccessRule { ImageId = 3, AccountId = 1, UserId = userId, GrantedByUserId = userId }],
            [new UploadPointsMonthly { AccountId = 1, PointsTotal = 1 }], false);
    }
}
