using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ReceiptFish.Web.Application.SearchEdit;
using ReceiptFish.Web.Controllers;
using Xunit;

namespace ReceiptFish.Tests;

public sealed class SearchEditControllerTests
{
    [Fact]
    public async Task SearchImages_ReturnsForbidden_WhenActorClaimMissing()
    {
        var controller = CreateController(new FakeSearchEditService(), authenticated: false);

        var result = await controller.SearchImages(1, null, null, 100, default);

        Assert.IsType<ForbidResult>(result.Result);
    }

    [Fact]
    public async Task CreateEditedIntent_ReturnsOk_WhenAuthorized()
    {
        var controller = CreateController(new FakeSearchEditService(), authenticated: true);

        var result = await controller.CreateEditedIntent(11, new CreateEditedImageIntentApiRequest(
            1,
            "edited.png",
            "image/png",
            1024,
            "revision"), default);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        Assert.IsType<EditedImageIntentApiResponse>(ok.Value);
    }

    [Fact]
    public async Task FinalizeEditedImage_ReturnsNotFound_WhenServiceReturnsNull()
    {
        var controller = CreateController(new FakeSearchEditService
        {
            ReturnNullOnFinalize = true
        }, authenticated: true);

        var result = await controller.FinalizeEditedImage(11, new FinalizeEditedImageApiRequest(
            1,
            "edited.png",
            "image/png",
            1024,
            "accounts/1/new.png",
            "revision"), default);

        Assert.IsType<NotFoundObjectResult>(result.Result);
    }

    [Fact]
    public async Task UpdateMetadata_ReturnsForbidden_WhenServiceRejectsActor()
    {
        var controller = CreateController(new FakeSearchEditService
        {
            ThrowUnauthorizedOnUpdate = true
        }, authenticated: true);

        var result = await controller.UpdateMetadata(22, new UpdateImageMetadataApiRequest(
            1,
            "notes",
            "{}"), default);

        Assert.IsType<ForbidResult>(result);
    }

    private static SearchEditController CreateController(ISearchEditService service, bool authenticated)
    {
        var controller = new SearchEditController(service)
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

    private sealed class FakeSearchEditService : ISearchEditService
    {
        public bool ReturnNullOnFinalize { get; init; }
        public bool ThrowUnauthorizedOnUpdate { get; init; }

        public Task<IReadOnlyList<SearchImageSummary>> SearchImagesAsync(SearchImagesRequest request, CancellationToken cancellationToken = default)
        {
            IReadOnlyList<SearchImageSummary> items = Array.Empty<SearchImageSummary>();
            return Task.FromResult(items);
        }

        public Task<bool> UpdateImageMetadataAsync(UpdateImageMetadataRequest request, CancellationToken cancellationToken = default)
        {
            if (ThrowUnauthorizedOnUpdate)
            {
                throw new UnauthorizedAccessException();
            }

            return Task.FromResult(true);
        }

        public Task<EditedImageIntentResponse> CreateEditedImageIntentAsync(CreateEditedImageIntentRequest request, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(new EditedImageIntentResponse(
                "Local",
                "receipt-fish-local",
                "accounts/1/edited.png",
                "https://upload.local/test",
                DateTimeOffset.UtcNow.AddMinutes(15),
                5 * 1024 * 1024,
                "accounts/1/original.png"));
        }

        public Task<SearchImageSummary?> FinalizeEditedImageAsync(FinalizeEditedImageRequest request, CancellationToken cancellationToken = default)
        {
            if (ReturnNullOnFinalize)
            {
                return Task.FromResult<SearchImageSummary?>(null);
            }

            return Task.FromResult<SearchImageSummary?>(new SearchImageSummary(
                request.ImageId,
                request.AccountId,
                2,
                "Company",
                request.FileName,
                request.ContentType,
                request.FileSizeBytes,
                request.ObjectKey,
                "notes",
                "{}",
                request.ActorId,
                DateTimeOffset.UtcNow.AddDays(-1),
                DateTimeOffset.UtcNow));
        }
    }
}
