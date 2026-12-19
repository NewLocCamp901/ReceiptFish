using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using ReceiptFish.Web.Components;
using Xunit;

namespace ReceiptFish.Tests;

public sealed class PageNavigationTests
{
    [Theory]
    [InlineData("Accountant", "/dashboard/companies")]
    [InlineData("Accountant", "/dashboard/users")]
    [InlineData("Accountant", "/dashboard/reports")]
    [InlineData("Client", "/dashboard/upload")]
    [InlineData("Client", "/dashboard/search-edit")]
    [InlineData("Client", "/dashboard/reports")]
    public void DashboardNavigation_IncludesRoleAllowedTabs(string role, string href)
    {
        var tabs = DashboardNavigationPolicy.GetTabs(role);

        Assert.Contains(tabs, tab => tab.Href == href);
    }

    [Fact]
    public void DashboardNavigation_HidesManagementTabsFromClients()
    {
        var tabs = DashboardNavigationPolicy.GetTabs("Client");

        Assert.DoesNotContain(tabs, tab => tab.Href == "/dashboard/companies");
        Assert.DoesNotContain(tabs, tab => tab.Href == "/dashboard/users");
    }

    [Theory]
    [InlineData("Mozilla/5.0 (iPhone; CPU iPhone OS 17_0 like Mac OS X)", null, true)]
    [InlineData("Mozilla/5.0 (Linux; Android 14; Pixel) AppleWebKit/537.36 Mobile Safari/537.36", null, true)]
    [InlineData("Mozilla/5.0 (Linux; Android 14; Tablet) AppleWebKit/537.36 Safari/537.36", null, false)]
    [InlineData("Mozilla/5.0 (iPad; CPU OS 17_0 like Mac OS X)", null, false)]
    [InlineData("Mozilla/5.0 (Windows NT 10.0; Win64; x64)", null, false)]
    [InlineData(null, null, false)]
    [InlineData("unrecognized", true, true)]
    [InlineData("Android Mobile", false, false)]
    public void PhoneBrowserPolicy_UsesMobileHintOrPhoneUserAgent(string? userAgent, bool? mobileHint, bool expected)
    {
        Assert.Equal(expected, PhoneBrowserPolicy.IsPhoneBrowser(userAgent, mobileHint));
    }

    [Theory]
    [InlineData("/")]
    [InlineData("/login")]
    [InlineData("/forgot-password")]
    [InlineData("/register")]
    [InlineData("/checkout")]
    [InlineData("/demo/upload")]
    [InlineData("/demo/email")]
    [InlineData("/demo/text")]
    [InlineData("/dashboard/upload")]
    [InlineData("/dashboard/upload/mobile")]
    [InlineData("/dashboard/search-edit")]
    [InlineData("/dashboard/reports")]
    [InlineData("/dashboard/companies")]
    [InlineData("/dashboard/users")]
    [InlineData("/logout")]
    [InlineData("/not-found")]
    public void ImplementedPageRoutes_AreDiscoverable(string route)
    {
        var assembly = typeof(DashboardNavigationPolicy).Assembly;
        var routes = assembly.GetTypes()
            .SelectMany(type => type.GetCustomAttributes(typeof(RouteAttribute), true).Cast<RouteAttribute>())
            .Select(attribute => attribute.Template)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        Assert.Contains(route, routes);
    }

    [Theory]
    [InlineData("/dashboard/upload")]
    [InlineData("/dashboard/upload/mobile")]
    [InlineData("/dashboard/search-edit")]
    [InlineData("/dashboard/reports")]
    [InlineData("/dashboard/companies")]
    [InlineData("/dashboard/users")]
    [InlineData("/logout")]
    public void DashboardRoutes_RequireAuthorization(string route)
    {
        var assembly = typeof(DashboardNavigationPolicy).Assembly;
        var pageType = assembly.GetTypes().SingleOrDefault(type =>
            type.GetCustomAttributes(typeof(RouteAttribute), true)
                .Cast<RouteAttribute>()
                .Any(attribute => string.Equals(attribute.Template, route, StringComparison.OrdinalIgnoreCase)));

        Assert.NotNull(pageType);
        Assert.NotEmpty(pageType.GetCustomAttributes(typeof(AuthorizeAttribute), true));
    }

    [Theory]
    [InlineData("/")]
    [InlineData("/login")]
    [InlineData("/forgot-password")]
    [InlineData("/register")]
    [InlineData("/checkout")]
    [InlineData("/demo/upload")]
    [InlineData("/demo/email")]
    [InlineData("/demo/text")]
    public void PublicRoutes_AllowAnonymous(string route)
    {
        var assembly = typeof(DashboardNavigationPolicy).Assembly;
        var pageType = assembly.GetTypes().Single(type =>
            type.GetCustomAttributes(typeof(RouteAttribute), true)
                .Cast<RouteAttribute>()
                .Any(attribute => string.Equals(attribute.Template, route, StringComparison.OrdinalIgnoreCase)));

        Assert.NotEmpty(pageType.GetCustomAttributes(typeof(AllowAnonymousAttribute), true));
    }

    [Theory]
    [InlineData("/dashboard/companies", "Accountant")]
    [InlineData("/dashboard/users", "Accountant")]
    public void ManagementRoutes_RequireAccountantRole(string route, string role)
    {
        var assembly = typeof(DashboardNavigationPolicy).Assembly;
        var pageType = assembly.GetTypes().Single(type =>
            type.GetCustomAttributes(typeof(RouteAttribute), true)
                .Cast<RouteAttribute>()
                .Any(attribute => string.Equals(attribute.Template, route, StringComparison.OrdinalIgnoreCase)));

        var authorize = Assert.IsType<AuthorizeAttribute>(
            Assert.Single(pageType.GetCustomAttributes(typeof(AuthorizeAttribute), true)));

        Assert.Equal(role, authorize.Roles);
    }
}
