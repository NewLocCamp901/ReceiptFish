using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace ReceiptFish.Web.Infrastructure.Identity;

public sealed class ApplicationUserClaimsPrincipalFactory(
    UserManager<ApplicationUser> userManager,
    IOptions<IdentityOptions> optionsAccessor)
    : UserClaimsPrincipalFactory<ApplicationUser>(userManager, optionsAccessor)
{
    protected override async Task<ClaimsIdentity> GenerateClaimsAsync(ApplicationUser user)
    {
        var identity = await base.GenerateClaimsAsync(user);

        identity.AddClaim(new Claim(ClaimTypes.Role, user.RoleType.ToString()));
        identity.AddClaim(new Claim("account_id", user.AccountId.ToString()));
        identity.AddClaim(new Claim("display_name", user.DisplayName));
        identity.AddClaim(new Claim("is_active", user.IsActive.ToString().ToLowerInvariant()));

        return identity;
    }
}
