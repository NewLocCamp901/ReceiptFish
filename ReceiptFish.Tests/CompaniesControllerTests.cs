using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ReceiptFish.Web.Application.Companies;
using ReceiptFish.Web.Controllers;
using Xunit;

namespace ReceiptFish.Tests;

public sealed class CompaniesControllerTests
{
    [Fact]
    public async Task GetCompanies_ReturnsOk_WithCompanyList()
    {
        var now = DateTimeOffset.UtcNow;
        var service = new FakeCompaniesService
        {
            Companies =
            [
                new CompanySummary(1, 42, "Alpha", "Notes", true, now, now),
                new CompanySummary(2, 42, "Beta", null, true, now, now)
            ]
        };

        var controller = CreateController(service, "actor-1");

        var result = await controller.GetCompanies(42, CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<List<CompanyApiResponse>>(ok.Value);

        Assert.Equal(2, response.Count);
        Assert.Equal("Alpha", response[0].Name);
    }

    [Fact]
    public async Task GetCompanies_ReturnsForbidden_WhenActorUnauthorized()
    {
        var service = new FakeCompaniesService
        {
            ThrowUnauthorizedOnGet = true
        };

        var controller = CreateController(service, "actor-unauthorized");

        var result = await controller.GetCompanies(42, CancellationToken.None);

        var forbidden = Assert.IsType<ObjectResult>(result.Result);
        Assert.Equal(403, forbidden.StatusCode);
    }

    [Fact]
    public async Task GetCompanies_ReturnsNotFound_WhenAccountMissing()
    {
        var service = new FakeCompaniesService
        {
            ThrowOnGet = true
        };

        var controller = CreateController(service, "actor-1");

        var result = await controller.GetCompanies(999, CancellationToken.None);

        var notFound = Assert.IsType<NotFoundObjectResult>(result.Result);
        var problem = Assert.IsType<ProblemDetails>(notFound.Value);

        Assert.Equal(404, problem.Status);
    }

    [Fact]
    public async Task CreateCompany_ReturnsCreated_WithCompanyId()
    {
        var service = new FakeCompaniesService
        {
            NextCompanyId = 123
        };

        var controller = CreateController(service, "actor-1");

        var result = await controller.CreateCompany(new CreateCompanyApiRequest
        {
            AccountId = 42,
            Name = "Contoso",
            Notes = "Notes",
            IsActive = true
        }, CancellationToken.None);

        var created = Assert.IsType<CreatedResult>(result.Result);
        var response = Assert.IsType<CreateCompanyResponse>(created.Value);

        Assert.Equal(123, response.CompanyId);
    }

    [Fact]
    public async Task CreateCompany_ReturnsForbidden_WhenActorUnauthorized()
    {
        var service = new FakeCompaniesService
        {
            ThrowUnauthorizedOnCreate = true
        };

        var controller = CreateController(service, "actor-unauthorized");

        var result = await controller.CreateCompany(new CreateCompanyApiRequest
        {
            AccountId = 42,
            Name = "Contoso",
            Notes = null,
            IsActive = true
        }, CancellationToken.None);

        var forbidden = Assert.IsType<ObjectResult>(result.Result);
        Assert.Equal(403, forbidden.StatusCode);
    }

    [Fact]
    public async Task UpdateCompany_ReturnsNoContent_WhenUpdated()
    {
        var service = new FakeCompaniesService
        {
            UpdateResult = true
        };

        var controller = CreateController(service, "actor-1");

        var result = await controller.UpdateCompany(5, new UpdateCompanyApiRequest
        {
            AccountId = 42,
            Name = "Updated",
            Notes = "Updated notes",
            IsActive = false
        }, CancellationToken.None);

        Assert.IsType<NoContentResult>(result);
    }

    [Fact]
    public async Task UpdateCompany_ReturnsForbidden_WhenActorUnauthorized()
    {
        var service = new FakeCompaniesService
        {
            ThrowUnauthorizedOnUpdate = true
        };

        var controller = CreateController(service, "actor-unauthorized");

        var result = await controller.UpdateCompany(5, new UpdateCompanyApiRequest
        {
            AccountId = 42,
            Name = "Updated",
            Notes = "Updated notes",
            IsActive = false
        }, CancellationToken.None);

        var forbidden = Assert.IsType<ObjectResult>(result);
        Assert.Equal(403, forbidden.StatusCode);
    }

    private static CompaniesController CreateController(ICompaniesService service, string actorId)
    {
        var controller = new CompaniesController(service)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(new ClaimsIdentity(
                    [
                        new Claim(ClaimTypes.NameIdentifier, actorId)
                    ], "TestAuth"))
                }
            }
        };

        return controller;
    }

    private sealed class FakeCompaniesService : ICompaniesService
    {
        public long NextCompanyId { get; init; } = 1;
        public IReadOnlyList<CompanySummary> Companies { get; init; } = Array.Empty<CompanySummary>();
        public bool ThrowOnGet { get; init; }
        public bool ThrowUnauthorizedOnGet { get; init; }
        public bool ThrowOnCreate { get; init; }
        public bool ThrowUnauthorizedOnCreate { get; init; }
        public bool ThrowUnauthorizedOnUpdate { get; init; }
        public bool UpdateResult { get; init; }

        public Task<IReadOnlyList<CompanySummary>> GetCompaniesAsync(long accountId, string actorId, CancellationToken cancellationToken = default)
        {
            if (ThrowUnauthorizedOnGet)
            {
                throw new UnauthorizedAccessException($"User {actorId} is forbidden.");
            }

            if (ThrowOnGet)
            {
                throw new InvalidOperationException($"Account {accountId} was not found.");
            }

            return Task.FromResult(Companies);
        }

        public Task<long> CreateCompanyAsync(CreateCompanyRequest request, CancellationToken cancellationToken = default)
        {
            if (ThrowUnauthorizedOnCreate)
            {
                throw new UnauthorizedAccessException($"User {request.ActorId} is forbidden.");
            }

            if (ThrowOnCreate)
            {
                throw new InvalidOperationException($"Account {request.AccountId} was not found.");
            }

            return Task.FromResult(NextCompanyId);
        }

        public Task<bool> UpdateCompanyAsync(UpdateCompanyRequest request, CancellationToken cancellationToken = default)
        {
            if (ThrowUnauthorizedOnUpdate)
            {
                throw new UnauthorizedAccessException($"User {request.ActorId} is forbidden.");
            }

            return Task.FromResult(UpdateResult);
        }
    }
}
