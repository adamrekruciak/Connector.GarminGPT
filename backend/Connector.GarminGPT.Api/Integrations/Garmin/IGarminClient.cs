namespace Connector.GarminGPT.Api.Integrations.Garmin;

public interface IGarminClient
{
    Task<IReadOnlyList<GarminActivityDto>> GetActivitiesAsync(
        int start,
        int limit,
        CancellationToken cancellationToken = default);

    Task<GarminActivityDetailsDto> GetActivityDetailsAsync(
        long activityId,
        CancellationToken cancellationToken = default);
}
