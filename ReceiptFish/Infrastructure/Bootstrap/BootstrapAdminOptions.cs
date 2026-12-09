namespace ReceiptFish.Web.Infrastructure.Bootstrap;

public sealed class BootstrapAdminOptions
{
    public const string SectionName = "BootstrapAdmin";

    public bool Enabled { get; set; }
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string FirmName { get; set; } = string.Empty;
    public string? AccountName { get; set; }
    public string? InitialCompanyName { get; set; }
}
