namespace Connector.GarminGPT.Api.Integrations.Garmin;

public interface IGarminClient
{
    Task<IReadOnlyList<GarminActivityDto>> GetActivitiesAsync(
        int start,
        int limit,
        CancellationToken cancellationToken = default);
}
