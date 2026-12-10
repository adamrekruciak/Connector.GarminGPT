using System.ComponentModel.DataAnnotations;
using Connector.GarminGPT.Api.Integrations.Garmin;
using Microsoft.AspNetCore.Mvc;

namespace Connector.GarminGPT.Api.Controllers;

[ApiController]
[Route("api/garmin")]
[Produces("application/json")]
public sealed class GarminController(
    IGarminClient garminClient,
    IWebHostEnvironment environment) : ControllerBase
{
    public const int MaxPageSize = 100;

    [HttpGet("activities")]
    [ProducesResponseType<IReadOnlyList<GarminActivityDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status502BadGateway)]
    public async Task<ActionResult<IReadOnlyList<GarminActivityDto>>> GetActivities(
        [FromQuery, Range(0, int.MaxValue)] int start = 0,
        [FromQuery, Range(1, MaxPageSize)] int limit = 20,
        CancellationToken cancellationToken = default)
    {
        if (!environment.IsDevelopment())
            return NotFound();

        var activities = await garminClient.GetActivitiesAsync(start, limit, cancellationToken);

        return Ok(activities);
    }

    [HttpGet("activities/{activityId:long}")]
    [ProducesResponseType<GarminActivityDetailsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status502BadGateway)]
    public async Task<ActionResult<GarminActivityDetailsDto>> GetActivityDetails(
        [Range(1, long.MaxValue)] long activityId,
        CancellationToken cancellationToken = default)
    {
        if (!environment.IsDevelopment())
            return NotFound();

        return Ok(await garminClient.GetActivityDetailsAsync(activityId, cancellationToken));
    }
}
