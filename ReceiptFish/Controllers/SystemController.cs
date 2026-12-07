using Microsoft.AspNetCore.Mvc;

namespace ReceiptFish.Web.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class SystemController : ControllerBase
{
    [HttpGet("health")]
    [ProducesResponseType<SystemHealthResponse>(StatusCodes.Status200OK)]
    public ActionResult<SystemHealthResponse> GetHealth()
    {
        return Ok(new SystemHealthResponse("ok", DateTimeOffset.UtcNow));
    }
}

public sealed record SystemHealthResponse(string Status, DateTimeOffset TimestampUtc);
