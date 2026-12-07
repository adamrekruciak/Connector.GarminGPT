using System.Net.Http.Headers;

namespace Connector.GarminGPT.Api.Integrations.Garmin;

public sealed class GarminClient(
    IHttpClientFactory httpClientFactory,
    GarminTokenProvider tokenProvider) : IGarminClient
{
    public async Task<IReadOnlyList<GarminActivityDto>>
        GetActivitiesAsync(
            int start = 0,
            int limit = 20,
            CancellationToken cancellationToken = default)
    {
        var token = await tokenProvider.GetTokenAsync(
            cancellationToken);

        using var client =
            httpClientFactory.CreateClient("Garmin");

        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            "activitylist-service/activities/search/activities" +
            $"?start={start}&limit={limit}");

        request.Headers.Authorization =
            new AuthenticationHeaderValue("Bearer", token);

        using var response = await client.SendAsync(
            request, cancellationToken);

        response.EnsureSuccessStatusCode();

        return await response.Content
            .ReadFromJsonAsync<List<GarminActivityDto>>(
                cancellationToken: cancellationToken)
            ?? [];
    }
}