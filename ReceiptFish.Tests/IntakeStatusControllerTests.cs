using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ReceiptFish.Web.Application.IntakeStatus;
using ReceiptFish.Web.Controllers;
using Xunit;

namespace ReceiptFish.Tests;

public sealed class IntakeStatusControllerTests
{
    [Fact]
    public async Task GetFeed_ReturnsForbidden_WhenActorClaimMissing()
    {
        var controller = CreateController(new FakeIntakeStatusService(), authenticated: false);

        var result = await controller.GetFeed(1, null, 50, default);

        Assert.IsType<ForbidResult>(result.Result);
    }

    [Fact]
    public async Task GetFeed_ReturnsForbidden_WhenServiceRejectsRequest()
    {
        var controller = CreateController(new FakeIntakeStatusService { ThrowUnauthorized = true }, authenticated: true);

        var result = await controller.GetFeed(1, null, 50, default);

        Assert.IsType<ForbidResult>(result.Result);
    }

    [Fact]
    public async Task GetFeed_ReturnsOk_WhenAuthorized()
    {
        var controller = CreateController(new FakeIntakeStatusService(), authenticated: true);

        var result = await controller.GetFeed(1, null, 50, default);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var payload = Assert.IsAssignableFrom<IReadOnlyList<IntakeStatusItemApiResponse>>(ok.Value);
        Assert.Single(payload);
        Assert.Equal("Email", payload[0].Channel);
    }

    private static IntakeStatusController CreateController(IIntakeStatusService service, bool authenticated)
    {
        var controller = new IntakeStatusController(service)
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

    private sealed class FakeIntakeStatusService : IIntakeStatusService
    {
        public bool ThrowUnauthorized { get; init; }

        public Task<IReadOnlyList<IntakeStatusItem>> GetFeedAsync(IntakeStatusFeedRequest request, CancellationToken cancellationToken = default)
        {
            if (ThrowUnauthorized)
            {
                throw new UnauthorizedAccessException();
            }

            IReadOnlyList<IntakeStatusItem> response =
            [
                new IntakeStatusItem(
                    "Email",
                    1,
                    10,
                    "sender@local",
                    "Processed",
                    DateTimeOffset.UtcNow,
                    DateTimeOffset.UtcNow,
                    "subject",
                    null)
            ];

            return Task.FromResult(response);
        }
    }
}
