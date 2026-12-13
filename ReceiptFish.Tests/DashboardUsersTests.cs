using System.Reflection;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ReceiptFish.Web.Application.Users;
using ReceiptFish.Web.Components.Pages;
using ReceiptFish.Web.Infrastructure.Identity;
using Xunit;

namespace ReceiptFish.Tests;

public sealed class DashboardUsersTests
{
    [Fact]
    public async Task Render_ShowsScopedCompanySelectorAndPassesAuthenticatedActor()
    {
        var service = new FakeUsersService();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IUsersService>(service);
        services.AddSingleton<AuthenticationStateProvider>(new TestAuthenticationStateProvider());
        await using var provider = services.BuildServiceProvider();
        await using var renderer = new HtmlRenderer(provider, provider.GetRequiredService<ILoggerFactory>());

        var html = await renderer.Dispatcher.InvokeAsync(async () =>
        {
            var output = await renderer.RenderComponentAsync<DashboardUsersContent>();
            return output.ToHtmlString();
        });

        Assert.Contains("Scoped Company", html);
        Assert.Contains("Select a company", html);
        Assert.Contains("/dashboard/companies", html);
        Assert.Equal(42, service.AccountId);
        Assert.Equal("actor-1", service.ActorId);
    }

    [Fact]
    public void UsersPage_RequiresManagementPolicy()
    {
        var authorization = typeof(UsersDashboard).GetCustomAttribute<AuthorizeAttribute>();
        Assert.NotNull(authorization);
        Assert.Equal(AuthPolicies.Management, authorization.Policy);
    }

    private sealed class TestAuthenticationStateProvider : AuthenticationStateProvider
    {
        public override Task<AuthenticationState> GetAuthenticationStateAsync()
        {
            var identity = new ClaimsIdentity(
            [
                new Claim(ClaimTypes.NameIdentifier, "actor-1"),
                new Claim(ClaimTypes.Role, "Accountant"),
                new Claim("account_id", "42")
            ], "Test");
            return Task.FromResult(new AuthenticationState(new ClaimsPrincipal(identity)));
        }
    }

    private sealed class FakeUsersService : IUsersService
    {
        public long AccountId { get; private set; }
        public string? ActorId { get; private set; }

        public Task<IReadOnlyList<UserManagementCompany>> GetAccessibleCompaniesAsync(long accountId, string actorId, CancellationToken cancellationToken = default)
        {
            AccountId = accountId;
            ActorId = actorId;
            return Task.FromResult<IReadOnlyList<UserManagementCompany>>([new(5, "Scoped Company", true, true)]);
        }

        public Task<IReadOnlyList<ClientUserSummary>> GetClientUsersAsync(long accountId, long companyId, string actorId, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();
        public Task<string> CreateClientUserAsync(CreateClientUserRequest request, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();
        public Task<bool> UpdateClientUserAsync(UpdateClientUserRequest request, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();
    }
}
