using System.Net.Http.Headers;
using Microsoft.Extensions.Options;

namespace Connector.GarminGPT.Api.Integrations.Garmin;

public sealed class GarminTokenProvider(
    IHttpClientFactory httpClientFactory,
    IOptions<GarminOptions> options)
{
    private readonly GarminOptions _options = options.Value;
    private readonly SemaphoreSlim _semaphore = new(1, 1);

    private string? _accessToken;
    private DateTimeOffset _expiresAt;

    public async Task<string> GetTokenAsync(
        CancellationToken cancellationToken = default)
    {
        await _semaphore.WaitAsync(cancellationToken);

        try
        {
            if (_accessToken is not null &&
                DateTimeOffset.UtcNow < _expiresAt)
            {
                return _accessToken;
            }

            using var client =
                httpClientFactory.CreateClient("Garmin");

            using var request = new HttpRequestMessage(
                HttpMethod.Post,
                "personalapitoken-service/personal-api/" +
                "personal-api-key/token");

            request.Headers.Authorization =
                new AuthenticationHeaderValue(
                    "ApiKey", _options.ApiKey);

            using var response = await client.SendAsync(
                request, cancellationToken);

            response.EnsureSuccessStatusCode();

            _accessToken = (await response.Content
                .ReadAsStringAsync(cancellationToken)).Trim();

            _expiresAt = DateTimeOffset.UtcNow.AddHours(23);

            return _accessToken;
        }
        finally
        {
            _semaphore.Release();
        }
    }
}