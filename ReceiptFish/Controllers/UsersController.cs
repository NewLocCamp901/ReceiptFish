using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ReceiptFish.Web.Application.Users;
using ReceiptFish.Web.Infrastructure.Identity;

namespace ReceiptFish.Web.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Policy = AuthPolicies.Management)]
public sealed class UsersController(IUsersService usersService) : ControllerBase
{
    [HttpGet("companies")]
    [ProducesResponseType<IReadOnlyList<UserManagementCompany>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<IReadOnlyList<UserManagementCompany>>> GetAccessibleCompanies(
        [FromQuery, Range(1, long.MaxValue)] long accountId, CancellationToken cancellationToken)
    {
        if (!TryResolveActorId(out var actorId)) return Forbid();
        try
        {
            return Ok(await usersService.GetAccessibleCompaniesAsync(accountId, actorId, cancellationToken));
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
    }

    [HttpGet]
    [ProducesResponseType<IReadOnlyList<ClientUserApiResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<ClientUserApiResponse>>> GetClientUsers(
        [FromQuery, Range(1, long.MaxValue)] long accountId,
        [FromQuery, Range(1, long.MaxValue)] long companyId,
        CancellationToken cancellationToken)
    {
        if (!TryResolveActorId(out var actorId))
        {
            return Forbid();
        }

        try
        {
            var users = await usersService.GetClientUsersAsync(accountId, companyId, actorId, cancellationToken);
            var response = users
                .Select(x => new ClientUserApiResponse(
                    x.UserId,
                    x.AccountId,
                    x.CompanyId,
                    x.Email,
                    x.DisplayName,
                    x.PhoneNumber,
                    x.IsActive,
                    x.CreatedUtc,
                    x.UpdatedUtc))
                .ToList();

            return Ok(response);
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new ProblemDetails
            {
                Title = "Forbidden.",
                Detail = ex.Message,
                Status = StatusCodes.Status403Forbidden
            });
        }
        catch (InvalidOperationException ex)
        {
            return NotFound(new ProblemDetails
            {
                Title = "Company was not found.",
                Detail = ex.Message,
                Status = StatusCodes.Status404NotFound
            });
        }
    }

    [HttpPost]
    [ProducesResponseType<CreateClientUserResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CreateClientUserResponse>> CreateClientUser(
        [FromBody] CreateClientUserApiRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            if (!TryResolveActorId(out var actorId))
            {
                return Forbid();
            }

            var userId = await usersService.CreateClientUserAsync(
                new CreateClientUserRequest(
                    request.AccountId,
                    request.CompanyId,
                    actorId,
                    request.Email,
                    request.DisplayName,
                    request.PhoneNumber,
                    request.IsActive),
                cancellationToken);

            return Created($"/api/users/{userId}", new CreateClientUserResponse(userId));
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new ProblemDetails
            {
                Title = "Forbidden.",
                Detail = ex.Message,
                Status = StatusCodes.Status403Forbidden
            });
        }
        catch (InvalidOperationException ex)
        {
            return NotFound(new ProblemDetails
            {
                Title = "Account or company was not found.",
                Detail = ex.Message,
                Status = StatusCodes.Status404NotFound
            });
        }
    }

    [HttpPut("{userId}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> UpdateClientUser(
        string userId,
        [FromBody] UpdateClientUserApiRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            if (!TryResolveActorId(out var actorId))
            {
                return Forbid();
            }

            var updated = await usersService.UpdateClientUserAsync(
                new UpdateClientUserRequest(
                    userId,
                    request.AccountId,
                    request.CompanyId,
                    actorId,
                    request.Email,
                    request.DisplayName,
                    request.PhoneNumber,
                    request.IsActive),
                cancellationToken);

            if (!updated)
            {
                return NotFound(new ProblemDetails
                {
                    Title = "Client user was not found.",
                    Detail = $"Client user {userId} for account {request.AccountId} was not found.",
                    Status = StatusCodes.Status404NotFound
                });
            }

            return NoContent();
        }
        catch (ClientMembershipException ex)
        {
            return Conflict(new ProblemDetails
            {
                Title = "Client membership cannot be updated.",
                Detail = ex.Message,
                Status = StatusCodes.Status409Conflict
            });
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new ProblemDetails
            {
                Title = "Forbidden.",
                Detail = ex.Message,
                Status = StatusCodes.Status403Forbidden
            });
        }
        catch (InvalidOperationException ex)
        {
            return NotFound(new ProblemDetails
            {
                Title = "Company was not found.",
                Detail = ex.Message,
                Status = StatusCodes.Status404NotFound
            });
        }
    }

    private bool TryResolveActorId(out string actorId)
    {
        actorId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        return !string.IsNullOrWhiteSpace(actorId);
    }
}

public sealed record CreateClientUserApiRequest
{
    [Range(1, long.MaxValue)]
    public long AccountId { get; init; }

    [Range(1, long.MaxValue)]
    public long CompanyId { get; init; }

    [Required, EmailAddress]
    public required string Email { get; init; }

    [Required, MaxLength(200)]
    public required string DisplayName { get; init; }

    [MaxLength(32)]
    public string? PhoneNumber { get; init; }

    public bool IsActive { get; init; } = true;
}

public sealed record UpdateClientUserApiRequest
{
    [Range(1, long.MaxValue)]
    public long AccountId { get; init; }

    [Range(1, long.MaxValue)]
    public long CompanyId { get; init; }

    [Required, EmailAddress]
    public required string Email { get; init; }

    [Required, MaxLength(200)]
    public required string DisplayName { get; init; }

    [MaxLength(32)]
    public string? PhoneNumber { get; init; }

    public bool IsActive { get; init; } = true;
}

public sealed record CreateClientUserResponse(string UserId);

public sealed record ClientUserApiResponse(
    string UserId,
    long AccountId,
    long CompanyId,
    string Email,
    string DisplayName,
    string? PhoneNumber,
    bool IsActive,
    DateTimeOffset CreatedUtc,
    DateTimeOffset UpdatedUtc);
