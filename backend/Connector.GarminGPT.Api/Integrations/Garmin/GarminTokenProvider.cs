using System.Globalization;
using System.Net.Http.Headers;
using System.Text.Json;
using Microsoft.Extensions.Options;

namespace Connector.GarminGPT.Api.Integrations.Garmin;

public sealed partial class GarminTokenProvider(
    IHttpClientFactory httpClientFactory,
    IOptions<GarminOptions> options,
    TimeProvider timeProvider,
    ILogger<GarminTokenProvider> logger) : IGarminTokenProvider, IDisposable
{
    public const string HttpClientName = "Garmin.Token";

    private const string TokenEndpoint = "personalapitoken-service/personal-api/personal-api-key/token";

    private static readonly TimeSpan DefaultTokenLifetime = TimeSpan.FromHours(24);
    private static readonly TimeSpan ExpirationSafetyMargin = TimeSpan.FromMinutes(5);

    private readonly SemaphoreSlim _refreshLock = new(1, 1);
    private volatile CachedToken? _cachedToken;

    public async Task<string> GetTokenAsync(CancellationToken cancellationToken = default)
    {
        if (TryGetValidToken(out var token))
            return token;

        await _refreshLock.WaitAsync(cancellationToken).ConfigureAwait(false);

        try
        {
            if (TryGetValidToken(out token))
                return token;

            var fetched = await RequestTokenAsync(cancellationToken).ConfigureAwait(false);
            _cachedToken = fetched;

            LogTokenObtained(logger, fetched.ExpiresAt);

            return fetched.Value;
        }
        finally
        {
            _refreshLock.Release();
        }
    }

    public void Invalidate(string rejectedToken)
    {
        var cached = _cachedToken;

        if (cached is not null && string.Equals(cached.Value, rejectedToken, StringComparison.Ordinal))
            Interlocked.CompareExchange(ref _cachedToken, null, cached);
    }

    public void Dispose() => _refreshLock.Dispose();

    private bool TryGetValidToken(out string token)
    {
        var cached = _cachedToken;

        if (cached is not null && timeProvider.GetUtcNow() < cached.ExpiresAt)
        {
            token = cached.Value;
            return true;
        }

        token = string.Empty;
        return false;
    }

    private async Task<CachedToken> RequestTokenAsync(CancellationToken cancellationToken)
    {
        var client = httpClientFactory.CreateClient(HttpClientName);

        using var request = new HttpRequestMessage(HttpMethod.Post, TokenEndpoint);
        request.Headers.Authorization = new AuthenticationHeaderValue("ApiKey", options.Value.ApiKey);

        using var response = await SendAsync(client, request, cancellationToken).ConfigureAwait(false);

        if (!response.IsSuccessStatusCode)
        {
            var statusCode = (int)response.StatusCode;
            var message = statusCode >= 500
                ? $"Garmin token service is temporarily unavailable (HTTP {statusCode}). Try again in a moment."
                : $"Garmin refused to issue an access token (HTTP {statusCode}). " +
                  "Check that the personal API key is valid and has not expired.";

            throw new GarminApiException(message, response.StatusCode);
        }

        var body = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
        var (value, lifetime) = ParseTokenResponse(body);

        var expiresAt = timeProvider.GetUtcNow() + lifetime - ExpirationSafetyMargin;

        return new CachedToken(value, expiresAt);
    }

    private static async Task<HttpResponseMessage> SendAsync(
        HttpClient client,
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        try
        {
            return await client.SendAsync(request, cancellationToken).ConfigureAwait(false);
        }
        catch (HttpRequestException exception)
        {
            throw new GarminApiException("Garmin token service is unreachable.", exception);
        }
        catch (TaskCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            throw new GarminApiException("Garmin token service did not respond in time.", exception);
        }
    }

    private static (string Token, TimeSpan Lifetime) ParseTokenResponse(string body)
    {
        var trimmed = body.Trim();

        if (trimmed.Length == 0)
            throw new GarminApiException("Garmin returned an empty access token.");

        if (trimmed[0] is not ('{' or '"'))
            return (trimmed, DefaultTokenLifetime);

        try
        {
            using var document = JsonDocument.Parse(trimmed);
            var root = document.RootElement;

            if (root.ValueKind == JsonValueKind.String)
                return (RequireToken(root.GetString()), DefaultTokenLifetime);

            var token = TryGetProperty(root, "access_token", "accessToken", "token")?.GetString();
            var lifetime = DefaultTokenLifetime;

            if (TryGetProperty(root, "expires_in", "expiresIn") is { } expiresIn &&
                TryReadSeconds(expiresIn, out var seconds) &&
                seconds > 0)
            {
                lifetime = TimeSpan.FromSeconds(Math.Min(seconds, DefaultTokenLifetime.TotalSeconds));
            }

            return (RequireToken(token), lifetime);
        }
        catch (JsonException exception)
        {
            throw new GarminApiException("Garmin returned an access token response that is not valid JSON.", exception);
        }
        catch (InvalidOperationException exception)
        {
            throw new GarminApiException("Garmin returned an access token response in an unexpected format.", exception);
        }
    }

    private static string RequireToken(string? token) =>
        string.IsNullOrWhiteSpace(token)
            ? throw new GarminApiException("Garmin access token response does not contain a token.")
            : token.Trim();

    private static JsonElement? TryGetProperty(JsonElement element, params ReadOnlySpan<string> names)
    {
        if (element.ValueKind != JsonValueKind.Object)
            return null;

        foreach (var name in names)
        {
            if (element.TryGetProperty(name, out var value))
                return value;
        }

        return null;
    }

    private static bool TryReadSeconds(JsonElement element, out double seconds)
    {
        seconds = 0;

        return element.ValueKind switch
        {
            JsonValueKind.Number => element.TryGetDouble(out seconds),
            JsonValueKind.String => double.TryParse(
                element.GetString(), NumberStyles.Float, CultureInfo.InvariantCulture, out seconds),
            _ => false,
        };
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Obtained Garmin access token valid until {ExpiresAt:O}.")]
    private static partial void LogTokenObtained(ILogger logger, DateTimeOffset expiresAt);

    private sealed record CachedToken(string Value, DateTimeOffset ExpiresAt);
}
