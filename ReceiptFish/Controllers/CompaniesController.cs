using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ReceiptFish.Web.Application.Companies;
using ReceiptFish.Web.Infrastructure.Identity;

namespace ReceiptFish.Web.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Policy = AuthPolicies.Management)]
public sealed class CompaniesController(ICompaniesService companiesService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<CompanyApiResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<CompanyApiResponse>>> GetCompanies(
        [FromQuery, Range(1, long.MaxValue)] long accountId,
        CancellationToken cancellationToken)
    {
        if (!TryResolveActorId(out var actorId))
        {
            return Forbid();
        }

        try
        {
            var companies = await companiesService.GetCompaniesAsync(accountId, actorId, cancellationToken);
            var response = companies
                .Select(x => new CompanyApiResponse(
                    x.CompanyId,
                    x.AccountId,
                    x.Name,
                    x.Notes,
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
                Title = "Account was not found.",
                Detail = ex.Message,
                Status = StatusCodes.Status404NotFound
            });
        }
    }

    [HttpPost]
    [ProducesResponseType<CreateCompanyResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CreateCompanyResponse>> CreateCompany([FromBody] CreateCompanyApiRequest request, CancellationToken cancellationToken)
    {
        try
        {
            if (!TryResolveActorId(out var actorId))
            {
                return Forbid();
            }

            var companyId = await companiesService.CreateCompanyAsync(
                new CreateCompanyRequest(
                    request.AccountId,
                    actorId,
                    request.Name,
                    request.Notes,
                    request.IsActive),
                cancellationToken);

            return Created($"/api/companies/{companyId}", new CreateCompanyResponse(companyId));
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
                Title = "Account was not found.",
                Detail = ex.Message,
                Status = StatusCodes.Status404NotFound
            });
        }
    }

    [HttpPut("{companyId:long}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> UpdateCompany(long companyId, [FromBody] UpdateCompanyApiRequest request, CancellationToken cancellationToken)
    {
        try
        {
            if (!TryResolveActorId(out var actorId))
            {
                return Forbid();
            }

            var updated = await companiesService.UpdateCompanyAsync(
                new UpdateCompanyRequest(
                    companyId,
                    request.AccountId,
                    actorId,
                    request.Name,
                    request.Notes,
                    request.IsActive),
                cancellationToken);

            if (!updated)
            {
                return NotFound(new ProblemDetails
                {
                    Title = "Company was not found.",
                    Detail = $"Company {companyId} for account {request.AccountId} was not found.",
                    Status = StatusCodes.Status404NotFound
                });
            }

            return NoContent();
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
    }

    private bool TryResolveActorId(out string actorId)
    {
        actorId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        return !string.IsNullOrWhiteSpace(actorId);
    }
}

public sealed record CreateCompanyApiRequest
{
    [Range(1, long.MaxValue)]
    public long AccountId { get; init; }

    [Required, MaxLength(200)]
    public required string Name { get; init; }

    [MaxLength(2000)]
    public string? Notes { get; init; }

    public bool IsActive { get; init; } = true;
}

public sealed record CreateCompanyResponse(long CompanyId);

public sealed record UpdateCompanyApiRequest
{
    [Range(1, long.MaxValue)]
    public long AccountId { get; init; }

    [Required, MaxLength(200)]
    public required string Name { get; init; }

    [MaxLength(2000)]
    public string? Notes { get; init; }

    public bool IsActive { get; init; } = true;
}

public sealed record CompanyApiResponse(
    long CompanyId,
    long AccountId,
    string Name,
    string? Notes,
    bool IsActive,
    DateTimeOffset CreatedUtc,
    DateTimeOffset UpdatedUtc);
