using Connector.GarminGPT.Api.Integrations.Garmin;
using Microsoft.AspNetCore.Mvc;

namespace Connector.GarminGPT.Api.Controllers;

[ApiController]
[Route("api/garmin")]
public sealed class GarminController(
    IGarminClient garminClient,
    IWebHostEnvironment environment) : ControllerBase
{
    [HttpGet("activities")]
    public async Task<ActionResult<IReadOnlyList<GarminActivityDto>>>
        GetActivities(
            [FromQuery] int start = 0,
            [FromQuery] int limit = 20,
            CancellationToken cancellationToken = default)
    {
        if (!environment.IsDevelopment())
            return NotFound();

        if (start < 0 || limit < 1 || limit > 100)
            return BadRequest("Invalid pagination parameters.");

        var activities = await garminClient.GetActivitiesAsync(
            start, limit, cancellationToken);

        return Ok(activities);
    }
}