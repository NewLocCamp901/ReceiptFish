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
    [InlineData("/")]
    [InlineData("/login")]
    [InlineData("/forgot-password")]
    [InlineData("/register")]
    [InlineData("/checkout")]
    [InlineData("/demo/upload")]
    [InlineData("/demo/email")]
    [InlineData("/demo/text")]
    [InlineData("/dashboard/upload")]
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
