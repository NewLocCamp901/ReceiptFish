using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ReceiptFish.Web.Application.Reports;
using ReceiptFish.Web.Controllers;
using Xunit;

namespace ReceiptFish.Tests;

public sealed class ReportsControllerTests
{
    [Fact]
    public async Task GetSummary_ReturnsForbidden_WhenActorClaimMissing()
    {
        var controller = CreateController(new FakeReportsService(), authenticated: false);

        var result = await controller.GetSummary(1, DateTimeOffset.UtcNow.AddDays(-7), DateTimeOffset.UtcNow, null, default);

        Assert.IsType<ForbidResult>(result.Result);
    }

    [Fact]
    public async Task GetSummary_ReturnsForbidden_WhenServiceRejectsRequest()
    {
        var controller = CreateController(new FakeReportsService
        {
            ThrowUnauthorized = true
        }, authenticated: true);

        var result = await controller.GetSummary(1, DateTimeOffset.UtcNow.AddDays(-7), DateTimeOffset.UtcNow, null, default);

        Assert.IsType<ForbidResult>(result.Result);
    }

    [Fact]
    public async Task GetSummary_ReturnsBadRequest_WhenRangeInvalid()
    {
        var controller = CreateController(new FakeReportsService
        {
            ThrowArgument = true
        }, authenticated: true);

        var result = await controller.GetSummary(1, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow.AddDays(-7), null, default);

        var objectResult = Assert.IsType<ObjectResult>(result.Result);
        Assert.IsType<ValidationProblemDetails>(objectResult.Value);
    }

    [Fact]
    public async Task GetSummary_ReturnsOk_WhenAuthorized()
    {
        var controller = CreateController(new FakeReportsService(), authenticated: true);

        var result = await controller.GetSummary(1, DateTimeOffset.UtcNow.AddDays(-7), DateTimeOffset.UtcNow, null, default);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        Assert.IsType<ReportsSummaryApiResponse>(ok.Value);
    }

    private static ReportsController CreateController(IReportsService service, bool authenticated)
    {
        var controller = new ReportsController(service)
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

    private sealed class FakeReportsService : IReportsService
    {
        public bool ThrowUnauthorized { get; init; }
        public bool ThrowArgument { get; init; }

        public Task<ReportsSummaryResponse> GetSummaryAsync(ReportsSummaryRequest request, CancellationToken cancellationToken = default)
        {
            if (ThrowUnauthorized)
            {
                throw new UnauthorizedAccessException();
            }

            if (ThrowArgument)
            {
                throw new ArgumentException("FromUtc must be less than or equal to ToUtc.");
            }

            return Task.FromResult(new ReportsSummaryResponse(
                request.FromUtc,
                request.ToUtc,
                [new CompanyActivitySummary(10, "Contoso", 4, 4200)],
                [new UserActivitySummary("u1", "User 1", "u1@receiptfish.local", 4, 4200)],
                [new MonthlyUploadPointsSummary("2026-12", 12)],
                12));
        }
    }
}
