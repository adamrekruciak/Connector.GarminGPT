namespace Connector.GarminGPT.Api.Integrations.Garmin;

public interface IGarminClient
{
    Task<IReadOnlyList<GarminActivityDto>> GetActivitiesAsync(
        int start = 0,
        int limit = 20,
        CancellationToken cancellationToken = default);
}