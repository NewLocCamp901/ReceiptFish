using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ReceiptFish.Web.Components;
using ReceiptFish.Web.Infrastructure.Identity;
using ReceiptFish.Web.Infrastructure.Persistence;
using ReceiptFish.Web.Infrastructure.Persistence.Enums;
using Xunit;

namespace ReceiptFish.Tests;

public sealed class LoginHttpTests
{
    [Theory]
    [InlineData("active@example.test", "TestPassword1!", true)]
    [InlineData("active@example.test", "WrongPassword1!", false)]
    [InlineData("inactive@example.test", "TestPassword1!", false)]
    [InlineData("missing@example.test", "TestPassword1!", false)]
    public async Task LoginForm_IssuesCookieOnlyForActiveUserWithValidPassword(string email, string password, bool succeeds)
    {
        await using var app = await StartAppAsync();
        var address = app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.Single();
        using var handler = new HttpClientHandler { AllowAutoRedirect = false, CookieContainer = new CookieContainer() };
        using var client = new HttpClient(handler) { BaseAddress = new Uri(address) };

        using var formResponse = await client.GetAsync("/login");
        Assert.Equal(HttpStatusCode.OK, formResponse.StatusCode);
        var html = await formResponse.Content.ReadAsStringAsync();
        var token = Regex.Match(html, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"");
        Assert.True(token.Success, "The login form must include an antiforgery token.");

        using var post = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["_handler"] = "login",
            ["__RequestVerificationToken"] = WebUtility.HtmlDecode(token.Groups[1].Value),
            ["model.Email"] = email,
            ["model.Password"] = password
        });
        using var response = await client.PostAsync("/login", post);
        var cookies = response.Headers.TryGetValues("Set-Cookie", out var values) ? values : [];

        if (succeeds)
        {
            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
            Assert.Equal(new Uri(client.BaseAddress!, "/dashboard/upload"), response.Headers.Location);
            Assert.Contains(cookies, cookie => cookie.StartsWith(".AspNetCore.Identity.Application=", StringComparison.Ordinal));
        }
        else
        {
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Contains("Invalid email address or password", await response.Content.ReadAsStringAsync());
            Assert.DoesNotContain(cookies, cookie => cookie.StartsWith(".AspNetCore.Identity.Application=", StringComparison.Ordinal));
        }
    }

    [Fact]
    public async Task ProtectedRoute_RedirectsToApplicationLogin()
    {
        await using var app = await StartAppAsync();
        var address = app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.Single();
        using var handler = new HttpClientHandler { AllowAutoRedirect = false };
        using var client = new HttpClient(handler) { BaseAddress = new Uri(address) };

        using var response = await client.GetAsync("/dashboard/upload");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.NotNull(response.Headers.Location);
        Assert.Equal("/login", response.Headers.Location!.AbsolutePath);
        Assert.Contains("ReturnUrl", response.Headers.Location.Query);
    }

    [Theory]
    [InlineData("/Account/Login")]
    [InlineData("/Identity/Account/Login")]
    public async Task IdentityLoginAliases_RenderLoginPage(string path)
    {
        await using var app = await StartAppAsync();
        var address = app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.Single();
        using var client = new HttpClient { BaseAddress = new Uri(address) };

        using var response = await client.GetAsync(path);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var html = await response.Content.ReadAsStringAsync();
        Assert.Contains("<h1>Login</h1>", html, StringComparison.Ordinal);
    }

    private static async Task<WebApplication> StartAppAsync()
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            ApplicationName = typeof(App).Assembly.GetName().Name,
            EnvironmentName = "Development"
        });
        var databaseName = Guid.NewGuid().ToString();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Services.AddRazorComponents().AddInteractiveServerComponents();
        builder.Services.AddDbContext<AppDbContext>(options => options.UseInMemoryDatabase(databaseName));
        builder.Services.AddIdentityCore<ApplicationUser>(options => options.User.RequireUniqueEmail = true)
            .AddEntityFrameworkStores<AppDbContext>()
            .AddSignInManager()
            .AddDefaultTokenProviders();
        builder.Services.AddAuthentication(IdentityConstants.ApplicationScheme).AddIdentityCookies();
        builder.Services.ConfigureApplicationCookie(options =>
        {
            options.LoginPath = "/login";
            options.AccessDeniedPath = "/login";
        });
        builder.Services.AddScoped<IUserClaimsPrincipalFactory<ApplicationUser>, ApplicationUserClaimsPrincipalFactory>();
        builder.Services.AddAuthorization();

        var app = builder.Build();
        app.UseAuthentication();
        app.UseAuthorization();
        app.UseAntiforgery();
        app.MapRazorComponents<App>().AddInteractiveServerRenderMode();

        using (var scope = app.Services.CreateScope())
        {
            var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            foreach (var (email, active) in new[] { ("active@example.test", true), ("inactive@example.test", false) })
            {
                var user = new ApplicationUser
                {
                    UserName = email,
                    Email = email,
                    EmailConfirmed = true,
                    AccountId = 1,
                    RoleType = RoleType.Accountant,
                    DisplayName = "Test User",
                    IsActive = active
                };
                var result = await users.CreateAsync(user, "TestPassword1!");
                Assert.True(result.Succeeded, string.Join(", ", result.Errors.Select(error => error.Description)));
            }
        }

        await app.StartAsync();
        return app;
    }
}
