using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;

namespace Connector.GarminGPT.Api.Integrations.Garmin;

public sealed partial class GarminClient(
    HttpClient httpClient,
    IGarminTokenProvider tokenProvider,
    ILogger<GarminClient> logger) : IGarminClient
{
    private const string ActivitiesEndpoint = "activitylist-service/activities/search/activities";

    public async Task<IReadOnlyList<GarminActivityDto>> GetActivitiesAsync(
        int start,
        int limit,
        CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(start);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(limit);

        var uri = string.Create(
            CultureInfo.InvariantCulture,
            $"{ActivitiesEndpoint}?start={start}&limit={limit}");

        using var response = await SendAuthorizedAsync(HttpMethod.Get, uri, cancellationToken).ConfigureAwait(false);

        if (!response.IsSuccessStatusCode)
        {
            LogRequestFailed(logger, uri, (int)response.StatusCode);

            throw new GarminApiException(
                $"Garmin activities request failed (HTTP {(int)response.StatusCode}).",
                response.StatusCode);
        }

        List<GarminActivityResponse>? activities;

        try
        {
            activities = await response.Content
                .ReadFromJsonAsync<List<GarminActivityResponse>>(cancellationToken)
                .ConfigureAwait(false);
        }
        catch (JsonException exception)
        {
            throw new GarminApiException("Garmin returned activities in an unexpected format.", exception);
        }

        return activities is null
            ? []
            : activities.ConvertAll(static activity => activity.ToDto());
    }

    private async Task<HttpResponseMessage> SendAuthorizedAsync(
        HttpMethod method,
        string uri,
        CancellationToken cancellationToken)
    {
        var token = await tokenProvider.GetTokenAsync(cancellationToken).ConfigureAwait(false);
        var response = await SendAsync(method, uri, token, cancellationToken).ConfigureAwait(false);

        if (response.StatusCode != HttpStatusCode.Unauthorized)
            return response;

        response.Dispose();
        tokenProvider.Invalidate(token);
        LogTokenRejected(logger);

        token = await tokenProvider.GetTokenAsync(cancellationToken).ConfigureAwait(false);

        return await SendAsync(method, uri, token, cancellationToken).ConfigureAwait(false);
    }

    private async Task<HttpResponseMessage> SendAsync(
        HttpMethod method,
        string uri,
        string token,
        CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(method, uri);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        try
        {
            return await httpClient.SendAsync(request, cancellationToken).ConfigureAwait(false);
        }
        catch (HttpRequestException exception)
        {
            throw new GarminApiException("Garmin API is unreachable.", exception);
        }
        catch (TaskCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            throw new GarminApiException("Garmin API did not respond in time.", exception);
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Garmin rejected the access token; requesting a new one.")]
    private static partial void LogTokenRejected(ILogger logger);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Garmin request {Uri} failed with HTTP {StatusCode}.")]
    private static partial void LogRequestFailed(ILogger logger, string uri, int statusCode);

    private sealed record GarminActivityResponse(
        long ActivityId,
        string? ActivityName,
        string? StartTimeLocal,
        double? Distance,
        double? Duration,
        double? AverageHR,
        double? MaxHR)
    {
        public GarminActivityDto ToDto() => new(
            ActivityId,
            ActivityName ?? string.Empty,
            StartTimeLocal ?? string.Empty,
            Distance,
            Duration,
            AverageHR,
            MaxHR);
    }
}
