using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using ReceiptFish.Web.Infrastructure.Identity;

namespace ReceiptFish.Web.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController(
    SignInManager<ApplicationUser> signInManager,
    UserManager<ApplicationUser> userManager) : ControllerBase
{
    [AllowAnonymous]
    [HttpPost("login")]
    [ProducesResponseType<LoginApiResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<LoginApiResponse>> Login(
        [FromBody] LoginApiRequest request,
        CancellationToken cancellationToken)
    {
        var user = await userManager.FindByEmailAsync(request.Email);
        if (user is null || !user.IsActive)
        {
            return Unauthorized(new ProblemDetails
            {
                Title = "Invalid email address or password.",
                Status = StatusCodes.Status401Unauthorized
            });
        }

        var result = await signInManager.PasswordSignInAsync(
            user,
            request.Password,
            isPersistent: false,
            lockoutOnFailure: true);

        if (!result.Succeeded)
        {
            return Unauthorized(new ProblemDetails
            {
                Title = "Invalid email address or password.",
                Status = StatusCodes.Status401Unauthorized
            });
        }

        cancellationToken.ThrowIfCancellationRequested();

        return Ok(new LoginApiResponse(user.Id, user.AccountId, user.RoleType.ToString(), user.DisplayName));
    }

    [Authorize]
    [HttpPost("logout")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<ActionResult> Logout()
    {
        await signInManager.SignOutAsync();
        return NoContent();
    }

    [AllowAnonymous]
    [HttpPost("password-reset-start")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<ActionResult> StartPasswordReset(
        [FromBody] PasswordResetStartApiRequest request,
        CancellationToken cancellationToken)
    {
        var user = await userManager.FindByEmailAsync(request.Email);
        if (user is not null && user.IsActive)
        {
            await userManager.GeneratePasswordResetTokenAsync(user);
        }

        cancellationToken.ThrowIfCancellationRequested();
        return NoContent();
    }
}

public sealed record LoginApiRequest(string Email, string Password);

public sealed record LoginApiResponse(string UserId, long AccountId, string Role, string DisplayName);

public sealed record PasswordResetStartApiRequest(string Email);
