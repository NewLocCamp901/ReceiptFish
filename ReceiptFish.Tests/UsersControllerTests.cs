using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ReceiptFish.Web.Application.Users;
using ReceiptFish.Web.Controllers;
using Xunit;

namespace ReceiptFish.Tests;

public sealed class UsersControllerTests
{
    [Fact]
    public async Task GetAccessibleCompanies_UsesPrincipalAndReturnsScopedCompanies()
    {
        var service = new FakeUsersService { Companies = [new UserManagementCompany(7, "Company", true, false)] };
        var controller = CreateController(service, "actor-1");
        var result = await controller.GetAccessibleCompanies(42, CancellationToken.None);
        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var companies = Assert.IsAssignableFrom<IReadOnlyList<UserManagementCompany>>(ok.Value);
        Assert.Equal(7, Assert.Single(companies).CompanyId);
        Assert.Equal("actor-1", service.LastActorId);
    }

    [Fact]
    public async Task GetAccessibleCompanies_ReturnsForbidden_WhenActorClaimIsMissing()
    {
        var controller = CreateController(new FakeUsersService(), "actor-1");
        controller.ControllerContext.HttpContext.User = new ClaimsPrincipal();
        var result = await controller.GetAccessibleCompanies(42, CancellationToken.None);
        Assert.IsType<ForbidResult>(result.Result);
    }

    [Fact]
    public async Task GetClientUsers_ReturnsOk_WhenCompanyExists()
    {
        var now = DateTimeOffset.UtcNow;
        var service = new FakeUsersService
        {
            Users =
            [
                new ClientUserSummary("user-1", 42, 100, "client1@receiptfish.local", "Client One", null, true, now, now),
                new ClientUserSummary("user-2", 42, 100, "client2@receiptfish.local", "Client Two", null, true, now, now)
            ]
        };

        var controller = CreateController(service, "actor-1");

        var result = await controller.GetClientUsers(42, 100, CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<List<ClientUserApiResponse>>(ok.Value);

        Assert.Equal(2, response.Count);
        Assert.Equal("Client One", response[0].DisplayName);
    }

    [Fact]
    public async Task GetClientUsers_ReturnsForbidden_WhenActorUnauthorized()
    {
        var service = new FakeUsersService
        {
            ThrowUnauthorizedOnGet = true
        };

        var controller = CreateController(service, "actor-unauthorized");

        var result = await controller.GetClientUsers(42, 100, CancellationToken.None);

        var forbidden = Assert.IsType<ObjectResult>(result.Result);
        Assert.Equal(403, forbidden.StatusCode);
    }

    [Fact]
    public async Task GetClientUsers_ReturnsNotFound_WhenCompanyMissing()
    {
        var service = new FakeUsersService
        {
            ThrowOnGet = true
        };

        var controller = CreateController(service, "actor-1");

        var result = await controller.GetClientUsers(42, 999, CancellationToken.None);

        var notFound = Assert.IsType<NotFoundObjectResult>(result.Result);
        var problem = Assert.IsType<ProblemDetails>(notFound.Value);

        Assert.Equal(404, problem.Status);
    }

    [Fact]
    public async Task CreateClientUser_ReturnsCreated_WithUserId()
    {
        var service = new FakeUsersService
        {
            NextUserId = "client-123"
        };

        var controller = CreateController(service, "actor-1");

        var result = await controller.CreateClientUser(new CreateClientUserApiRequest
        {
            AccountId = 42,
            CompanyId = 100,
            Email = "client@receiptfish.local",
            DisplayName = "Client User",
            IsActive = true
        }, CancellationToken.None);

        var created = Assert.IsType<CreatedResult>(result.Result);
        var response = Assert.IsType<CreateClientUserResponse>(created.Value);

        Assert.Equal("client-123", response.UserId);
    }

    [Fact]
    public async Task CreateClientUser_ReturnsForbidden_WhenActorUnauthorized()
    {
        var service = new FakeUsersService
        {
            ThrowUnauthorizedOnCreate = true
        };

        var controller = CreateController(service, "actor-unauthorized");

        var result = await controller.CreateClientUser(new CreateClientUserApiRequest
        {
            AccountId = 42,
            CompanyId = 100,
            Email = "client@receiptfish.local",
            DisplayName = "Client User",
            IsActive = true
        }, CancellationToken.None);

        var forbidden = Assert.IsType<ObjectResult>(result.Result);
        Assert.Equal(403, forbidden.StatusCode);
    }

    [Fact]
    public async Task UpdateClientUser_ReturnsNoContent_WhenUpdated()
    {
        var service = new FakeUsersService
        {
            UpdateResult = true
        };

        var controller = CreateController(service, "actor-1");

        var result = await controller.UpdateClientUser("user-1", new UpdateClientUserApiRequest
        {
            AccountId = 42,
            CompanyId = 100,
            Email = "updated@receiptfish.local",
            DisplayName = "Updated User",
            IsActive = false
        }, CancellationToken.None);

        Assert.IsType<NoContentResult>(result);
    }

    [Fact]
    public async Task UpdateClientUser_ReturnsForbidden_WhenActorUnauthorized()
    {
        var service = new FakeUsersService
        {
            ThrowUnauthorizedOnUpdate = true
        };

        var controller = CreateController(service, "actor-unauthorized");

        var result = await controller.UpdateClientUser("user-1", new UpdateClientUserApiRequest
        {
            AccountId = 42,
            CompanyId = 100,
            Email = "updated@receiptfish.local",
            DisplayName = "Updated User",
            IsActive = false
        }, CancellationToken.None);

        var forbidden = Assert.IsType<ObjectResult>(result);
        Assert.Equal(403, forbidden.StatusCode);
    }

    [Fact]
    public async Task UpdateClientUser_ReturnsConflict_WhenMembershipIsAmbiguous()
    {
        var controller = CreateController(new FakeUsersService { ThrowMembershipConflict = true }, "actor-1");
        var result = await controller.UpdateClientUser("user-1", new UpdateClientUserApiRequest
        {
            AccountId = 42,
            CompanyId = 100,
            Email = "client@example.com",
            DisplayName = "Client"
        }, CancellationToken.None);
        var conflict = Assert.IsType<ConflictObjectResult>(result);
        Assert.Equal(409, Assert.IsType<ProblemDetails>(conflict.Value).Status);
    }

    private static UsersController CreateController(IUsersService service, string actorId)
    {
        var controller = new UsersController(service)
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

    private sealed class FakeUsersService : IUsersService
    {
        public IReadOnlyList<ClientUserSummary> Users { get; init; } = Array.Empty<ClientUserSummary>();
        public bool ThrowOnGet { get; init; }
        public bool ThrowUnauthorizedOnGet { get; init; }
        public bool ThrowOnCreate { get; init; }
        public bool ThrowUnauthorizedOnCreate { get; init; }
        public bool ThrowUnauthorizedOnUpdate { get; init; }
        public bool ThrowMembershipConflict { get; init; }
        public bool UpdateResult { get; init; }
        public string NextUserId { get; init; } = "user-1";
        public IReadOnlyList<UserManagementCompany> Companies { get; init; } = Array.Empty<UserManagementCompany>();
        public string? LastActorId { get; private set; }

        public Task<IReadOnlyList<UserManagementCompany>> GetAccessibleCompaniesAsync(long accountId, string actorId, CancellationToken cancellationToken = default)
        {
            LastActorId = actorId;
            return Task.FromResult(Companies);
        }

        public Task<IReadOnlyList<ClientUserSummary>> GetClientUsersAsync(long accountId, long companyId, string actorId, CancellationToken cancellationToken = default)
        {
            if (ThrowUnauthorizedOnGet)
            {
                throw new UnauthorizedAccessException($"User {actorId} is forbidden.");
            }

            if (ThrowOnGet)
            {
                throw new InvalidOperationException($"Company {companyId} for account {accountId} was not found.");
            }

            return Task.FromResult(Users);
        }

        public Task<string> CreateClientUserAsync(CreateClientUserRequest request, CancellationToken cancellationToken = default)
        {
            if (ThrowUnauthorizedOnCreate)
            {
                throw new UnauthorizedAccessException($"User {request.ActorId} is forbidden.");
            }

            if (ThrowOnCreate)
            {
                throw new InvalidOperationException("Account or company was not found.");
            }

            return Task.FromResult(NextUserId);
        }

        public Task<bool> UpdateClientUserAsync(UpdateClientUserRequest request, CancellationToken cancellationToken = default)
        {
            if (ThrowUnauthorizedOnUpdate)
            {
                throw new UnauthorizedAccessException($"User {request.ActorId} is forbidden.");
            }
            if (ThrowMembershipConflict)
            {
                throw new ClientMembershipException("Ambiguous membership.");
            }

            return Task.FromResult(UpdateResult);
        }
    }
}
