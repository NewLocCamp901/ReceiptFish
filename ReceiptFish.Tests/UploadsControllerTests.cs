using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ReceiptFish.Web.Application.Uploads;
using ReceiptFish.Web.Controllers;
using Xunit;

namespace ReceiptFish.Tests;

public sealed class UploadsControllerTests
{
    [Theory]
    [InlineData(10 * 1024 * 1024, true)]
    [InlineData(10 * 1024 * 1024 + 1, false)]
    public void UploadRequests_ValidateFileSizeBoundary(int size, bool valid)
    {
        object[] requests =
        [
            new CreateUploadIntentApiRequest(1, 1, "receipt.pdf", "application/pdf", size, null),
            new FinalizeUploadApiRequest(1, 1, "receipt.pdf", "application/pdf", size, "object", null)
        ];

        foreach (var request in requests)
        {
            var results = new List<ValidationResult>();
            Assert.Equal(valid, Validator.TryValidateObject(request, new ValidationContext(request), results, true));
            if (!valid)
            {
                Assert.Contains(results, x => x.MemberNames.Contains("FileSizeBytes"));
            }
        }
    }

    [Fact]
    public async Task CreateIntent_ReturnsForbidden_WhenActorClaimMissing()
    {
        var controller = CreateController(new FakeUploadsService(), authenticated: false);

        var result = await controller.CreateIntent(new CreateUploadIntentApiRequest(
            1,
            1,
            "receipt.pdf",
            "application/pdf",
            1024,
            null), default);

        Assert.IsType<ForbidResult>(result.Result);
    }

    [Fact]
    public async Task CreateIntent_ReturnsForbidden_WhenServiceRejectsActor()
    {
        var controller = CreateController(new FakeUploadsService
        {
            ThrowUnauthorizedOnIntent = true
        }, authenticated: true);

        var result = await controller.CreateIntent(new CreateUploadIntentApiRequest(
            1,
            1,
            "receipt.pdf",
            "application/pdf",
            1024,
            null), default);

        Assert.IsType<ForbidResult>(result.Result);
    }

    [Fact]
    public async Task CreateIntent_ReturnsIntent_WhenAuthorized()
    {
        var controller = CreateController(new FakeUploadsService(), authenticated: true);

        var result = await controller.CreateIntent(new CreateUploadIntentApiRequest(
            1,
            1,
            "receipt.pdf",
            "application/pdf",
            1024,
            null), default);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        Assert.IsType<UploadIntentApiResponse>(ok.Value);
    }

    [Fact]
    public async Task Finalize_ReturnsForbidden_WhenServiceRejectsActor()
    {
        var controller = CreateController(new FakeUploadsService
        {
            ThrowUnauthorizedOnFinalize = true
        }, authenticated: true);

        var result = await controller.Finalize(new FinalizeUploadApiRequest(
            1,
            1,
            "receipt.pdf",
            "application/pdf",
            1024,
            "accounts/1/receipt.pdf",
            null), default);

        Assert.IsType<ForbidResult>(result.Result);
    }

    [Fact]
    public async Task GetRecent_ReturnsForbidden_WhenActorClaimMissing()
    {
        var controller = CreateController(new FakeUploadsService(), authenticated: false);

        var result = await controller.GetRecent(1, null, default);

        Assert.IsType<ForbidResult>(result.Result);
    }

    private static UploadsController CreateController(IUploadsService service, bool authenticated)
    {
        var controller = new UploadsController(service)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext()
            }
        };

        if (authenticated)
        {
            controller.ControllerContext.HttpContext.User = new ClaimsPrincipal(new ClaimsIdentity(new[]
            {
                new Claim(ClaimTypes.NameIdentifier, "actor-1")
            }, "TestAuth"));
        }

        return controller;
    }

    private sealed class FakeUploadsService : IUploadsService
    {
        public bool ThrowUnauthorizedOnIntent { get; init; }
        public bool ThrowUnauthorizedOnFinalize { get; init; }

        public Task<UploadIntentResponse> CreateUploadIntentAsync(CreateUploadIntentRequest request, CancellationToken cancellationToken = default)
        {
            if (ThrowUnauthorizedOnIntent)
            {
                throw new UnauthorizedAccessException();
            }

            return Task.FromResult(new UploadIntentResponse(
                "Local",
                "receipt-fish-local",
                "accounts/1/receipt.pdf",
                "https://upload.local/test",
                DateTimeOffset.UtcNow.AddMinutes(15),
                10 * 1024 * 1024));
        }

        public Task<UploadSummary?> FinalizeUploadAsync(FinalizeUploadRequest request, CancellationToken cancellationToken = default)
        {
            if (ThrowUnauthorizedOnFinalize)
            {
                throw new UnauthorizedAccessException();
            }

            return Task.FromResult<UploadSummary?>(new UploadSummary(
                1,
                request.AccountId,
                request.CompanyId,
                request.FileName,
                request.ContentType,
                request.FileSizeBytes,
                "Local",
                "receipt-fish-local",
                request.ObjectKey,
                "version-1",
                request.Notes ?? string.Empty,
                1,
                DateTimeOffset.UtcNow));
        }

        public Task<IReadOnlyList<UploadSummary>> ListRecentUploadsAsync(long accountId, long? companyId, string actorId, CancellationToken cancellationToken = default)
        {
            IReadOnlyList<UploadSummary> items = Array.Empty<UploadSummary>();
            return Task.FromResult(items);
        }
    }
}
