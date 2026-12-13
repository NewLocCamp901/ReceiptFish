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
    public async Task GetSummary_ReturnsForbidden_WhenActorClaimIsMissing()
    {
        var controller = CreateController(new FakeReportsService(), authenticated: false);

        var result = await controller.GetSummary(1, DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow, default);

        Assert.IsType<ForbidResult>(result.Result);
    }

    [Fact]
    public async Task GetSummary_ReturnsReport_WhenAuthorized()
    {
        var controller = CreateController(new FakeReportsService(), authenticated: true);

        var result = await controller.GetSummary(1, DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow, default);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        Assert.IsType<ReportsSummary>(ok.Value);
    }

    [Fact]
    public async Task GetSummary_ReturnsValidationProblem_WhenDateRangeIsInvalid()
    {
        var controller = CreateController(new FakeReportsService { RejectDateRange = true }, authenticated: true);

        var result = await controller.GetSummary(1, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow.AddDays(-1), default);

        var badRequest = Assert.IsType<BadRequestObjectResult>(result.Result);
        var problem = Assert.IsType<ProblemDetails>(badRequest.Value);
        Assert.Equal(StatusCodes.Status400BadRequest, problem.Status);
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
        public bool RejectDateRange { get; init; }

        public Task<ReportsSummary> GetSummaryAsync(ReportsRequest request, CancellationToken cancellationToken = default)
        {
            if (RejectDateRange)
            {
                throw new ArgumentException("Invalid date range.");
            }

            return Task.FromResult(new ReportsSummary(
                request.StartUtc,
                request.EndUtc,
                0,
                0,
                Array.Empty<CompanyActivitySummary>(),
                Array.Empty<UserActivitySummary>(),
                Array.Empty<MonthlyUploadPointsSummary>()));
        }
    }
}
