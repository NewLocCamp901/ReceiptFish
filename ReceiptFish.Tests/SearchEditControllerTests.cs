using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ReceiptFish.Web.Application.SearchEdit;
using ReceiptFish.Web.Controllers;
using Xunit;

namespace ReceiptFish.Tests;

public sealed class SearchEditControllerTests
{
    [Theory]
    [InlineData(10 * 1024 * 1024, true)]
    [InlineData(10 * 1024 * 1024 + 1, false)]
    public void EditedImageRequests_ValidateFileSizeBoundary(int size, bool valid)
    {
        object[] requests =
        [
            new CreateEditedImageIntentApiRequest(1, "edited.png", "image/png", size),
            new FinalizeEditedImageApiRequest(1, "edited.png", "image/png", size, "object", "note")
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
    public async Task SearchImages_ReturnsForbidden_WhenActorClaimMissing()
    {
        var controller = CreateController(new FakeSearchEditService(), authenticated: false);

        var result = await controller.SearchImages(1, null, null, default);

        Assert.IsType<ForbidResult>(result.Result);
    }

    [Fact]
    public async Task SearchImages_ReturnsForbidden_WhenServiceRejectsRequest()
    {
        var controller = CreateController(new FakeSearchEditService
        {
            ThrowUnauthorizedOnSearch = true
        }, authenticated: true);

        var result = await controller.SearchImages(1, null, null, default);

        Assert.IsType<ForbidResult>(result.Result);
    }

    [Fact]
    public async Task GetImage_ReturnsNotFound_WhenMissing()
    {
        var controller = CreateController(new FakeSearchEditService
        {
            ReturnNullOnGet = true
        }, authenticated: true);

        var result = await controller.GetImage(5, 1, default);

        Assert.IsType<NotFoundResult>(result.Result);
    }

    [Fact]
    public async Task UpdateMetadata_ReturnsNoContent_WhenUpdated()
    {
        var controller = CreateController(new FakeSearchEditService
        {
            UpdateResult = true
        }, authenticated: true);

        var result = await controller.UpdateMetadata(7, new UpdateImageMetadataApiRequest(1, "text", "{}"), default);

        Assert.IsType<NoContentResult>(result);
    }

    [Fact]
    public async Task FinalizeEditedImage_ReturnsForbidden_WhenUnauthorized()
    {
        var controller = CreateController(new FakeSearchEditService
        {
            ThrowUnauthorizedOnFinalize = true
        }, authenticated: true);

        var result = await controller.FinalizeEditedImage(7, new FinalizeEditedImageApiRequest(
            1,
            "edited.png",
            "image/png",
            1000,
            "accounts/1/key.png",
            "note"), default);

        Assert.IsType<ForbidResult>(result.Result);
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
        public bool ThrowUnauthorizedOnSearch { get; init; }
        public bool ReturnNullOnGet { get; init; }
        public bool UpdateResult { get; init; }
        public bool ThrowUnauthorizedOnFinalize { get; init; }

        public Task<IReadOnlyList<ImageSearchResult>> SearchImagesAsync(SearchImagesRequest request, CancellationToken cancellationToken = default)
        {
            if (ThrowUnauthorizedOnSearch)
            {
                throw new UnauthorizedAccessException();
            }

            IReadOnlyList<ImageSearchResult> list =
            [
                new ImageSearchResult(1, request.AccountId, 10, "sample.pdf", "application/pdf", 1000, "Local", "obj", "text", "{}", DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, "WebUpload")
            ];
            return Task.FromResult(list);
        }

        public Task<ImageSearchResult?> GetImageAsync(long accountId, long imageId, string actorId, CancellationToken cancellationToken = default)
        {
            if (ReturnNullOnGet)
            {
                return Task.FromResult<ImageSearchResult?>(null);
            }

            return Task.FromResult<ImageSearchResult?>(new ImageSearchResult(imageId, accountId, 10, "sample.pdf", "application/pdf", 1000, "Local", "obj", "text", "{}", DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, "WebUpload"));
        }

        public Task<bool> UpdateImageMetadataAsync(UpdateImageMetadataRequest request, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(UpdateResult);
        }

        public Task<EditedImageIntentResponse> CreateEditedImageIntentAsync(CreateEditedImageIntentRequest request, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(new EditedImageIntentResponse("Local", "bucket", "obj", "https://upload.local", DateTimeOffset.UtcNow.AddMinutes(15), 10 * 1024 * 1024));
        }

        public Task<ImageSearchResult?> FinalizeEditedImageAsync(FinalizeEditedImageRequest request, CancellationToken cancellationToken = default)
        {
            if (ThrowUnauthorizedOnFinalize)
            {
                throw new UnauthorizedAccessException();
            }

            return Task.FromResult<ImageSearchResult?>(new ImageSearchResult(2, request.AccountId, 10, request.FileName, request.ContentType, request.FileSizeBytes, "Local", request.ObjectKey, "text", "{}", DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, "Edited"));
        }
    }
}
