namespace ReceiptFish.Web.Components;

public sealed record DashboardTab(string Label, string Href);

public static class DashboardNavigationPolicy
{
    public static IReadOnlyList<DashboardTab> GetTabs(string? role)
    {
        var tabs = new List<DashboardTab>
        {
            new("Upload", "/dashboard/upload"),
            new("Search & Edit", "/dashboard/search-edit"),
            new("Reports", "/dashboard/reports")
        };

        if (string.Equals(role, "Accountant", StringComparison.OrdinalIgnoreCase))
        {
            tabs.Add(new DashboardTab("Companies", "/dashboard/companies"));
            tabs.Add(new DashboardTab("Users", "/dashboard/users"));
        }

        return tabs;
    }
}
