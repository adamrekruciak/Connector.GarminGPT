namespace Connector.GarminGPT.Api.Integrations.Garmin;

public interface IGarminTokenProvider
{
    Task<string> GetTokenAsync(CancellationToken cancellationToken = default);

    void Invalidate(string rejectedToken);
}
