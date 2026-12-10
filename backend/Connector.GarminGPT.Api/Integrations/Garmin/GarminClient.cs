using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Connector.GarminGPT.Api.Integrations.Garmin;

public sealed partial class GarminClient(
    HttpClient httpClient,
    IGarminTokenProvider tokenProvider,
    ILogger<GarminClient> logger) : IGarminClient
{
    private const string ActivitiesEndpoint = "activitylist-service/activities/search/activities";
    private const string ActivityEndpoint = "activity-service/activity";
    private const string ActivityFileEndpoint = "download-service/files/activity";
    private const string HeartRateZonesEndpoint = "biometric-service/heartRateZones/v2";

    private const string JsonMediaType = "application/json";
    private const string AnyMediaType = "*/*";

    private const int SameDayActivitiesLimit = 50;
    private const string GarminDateFormat = "yyyy-MM-dd";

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

        var activities = await GetJsonAsync<List<GarminActivityListItemResponse>>(uri, cancellationToken)
            .ConfigureAwait(false);

        return activities is null
            ? []
            : activities.ConvertAll(static activity => activity.ToDto());
    }

    public async Task<GarminActivityDetailsDto> GetActivityDetailsAsync(
        long activityId,
        CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(activityId);

        var activityTask = GetJsonAsync<GarminActivityDetailsResponse>(
            string.Create(CultureInfo.InvariantCulture, $"{ActivityEndpoint}/{activityId}"),
            cancellationToken);
        var lapsTask = GetLapsAsync(activityId, cancellationToken);
        var zonesTask = GetJsonAsync<List<GarminHeartRateZonesResponse>>(HeartRateZonesEndpoint, cancellationToken);

        await Task.WhenAll(activityTask, lapsTask, zonesTask).ConfigureAwait(false);

        var activity = await activityTask.ConfigureAwait(false)
            ?? throw new GarminApiException("Garmin returned an empty activity.");
        var laps = await lapsTask.ConfigureAwait(false);
        var zoneBoundaries = SelectZoneBoundaries(await zonesTask.ConfigureAwait(false), activity.ActivityType?.TypeKey);
        var listItem = await FindListItemAsync(activityId, activity.Summary?.StartTimeLocal, cancellationToken)
            .ConfigureAwait(false);

        var summary = activity.ToSummaryDto() with { Vo2Max = listItem?.Vo2MaxValue };

        return new GarminActivityDetailsDto(summary, laps, BuildHeartRateZones(zoneBoundaries, listItem));
    }

    private async Task<GarminActivityListItemResponse?> FindListItemAsync(
        long activityId,
        string? startTimeLocal,
        CancellationToken cancellationToken)
    {
        if (startTimeLocal is null || startTimeLocal.Length < GarminDateFormat.Length)
            return null;

        var date = startTimeLocal[..GarminDateFormat.Length];

        if (!DateOnly.TryParseExact(date, GarminDateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out _))
            return null;

        var uri = string.Create(
            CultureInfo.InvariantCulture,
            $"{ActivitiesEndpoint}?start=0&limit={SameDayActivitiesLimit}&startDate={date}&endDate={date}");

        var activities = await GetJsonAsync<List<GarminActivityListItemResponse>>(uri, cancellationToken)
            .ConfigureAwait(false);

        return activities?.Find(activity => activity.ActivityId == activityId);
    }

    private async Task<IReadOnlyList<GarminLapDto>> GetLapsAsync(long activityId, CancellationToken cancellationToken)
    {
        var uri = string.Create(CultureInfo.InvariantCulture, $"{ActivityFileEndpoint}/{activityId}");

        using var response = await SendAuthorizedAsync(uri, AnyMediaType, cancellationToken).ConfigureAwait(false);
        EnsureSuccess(response, uri);

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
        using var buffer = new MemoryStream();
        await stream.CopyToAsync(buffer, cancellationToken).ConfigureAwait(false);
        buffer.Position = 0;

        return GarminFitFileParser.ParseLaps(buffer);
    }

    private async Task<T?> GetJsonAsync<T>(string uri, CancellationToken cancellationToken)
    {
        using var response = await SendAuthorizedAsync(uri, JsonMediaType, cancellationToken).ConfigureAwait(false);
        EnsureSuccess(response, uri);

        try
        {
            return await response.Content.ReadFromJsonAsync<T>(cancellationToken).ConfigureAwait(false);
        }
        catch (JsonException exception)
        {
            throw new GarminApiException("Garmin returned data in an unexpected format.", exception);
        }
    }

    private void EnsureSuccess(HttpResponseMessage response, string uri)
    {
        if (response.IsSuccessStatusCode)
            return;

        LogRequestFailed(logger, uri, (int)response.StatusCode);

        throw new GarminApiException(
            $"Garmin request failed (HTTP {(int)response.StatusCode}).",
            response.StatusCode);
    }

    private async Task<HttpResponseMessage> SendAuthorizedAsync(
        string uri,
        string accept,
        CancellationToken cancellationToken)
    {
        var token = await tokenProvider.GetTokenAsync(cancellationToken).ConfigureAwait(false);
        var response = await SendAsync(uri, accept, token, cancellationToken).ConfigureAwait(false);

        if (response.StatusCode != HttpStatusCode.Unauthorized)
            return response;

        response.Dispose();
        tokenProvider.Invalidate(token);
        LogTokenRejected(logger);

        token = await tokenProvider.GetTokenAsync(cancellationToken).ConfigureAwait(false);

        return await SendAsync(uri, accept, token, cancellationToken).ConfigureAwait(false);
    }

    private async Task<HttpResponseMessage> SendAsync(
        string uri,
        string accept,
        string token,
        CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, uri);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        request.Headers.Accept.ParseAdd(accept);

        try
        {
            return await httpClient
                .SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken)
                .ConfigureAwait(false);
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

    private static GarminHeartRateZonesResponse? SelectZoneBoundaries(
        IReadOnlyList<GarminHeartRateZonesResponse>? zones,
        string? activityType)
    {
        if (zones is null || zones.Count == 0)
            return null;

        var sport = activityType switch
        {
            not null when activityType.Contains("running", StringComparison.OrdinalIgnoreCase) => "RUNNING",
            not null when activityType.Contains("cycling", StringComparison.OrdinalIgnoreCase) => "CYCLING",
            _ => "DEFAULT",
        };

        return zones.FirstOrDefault(zone => string.Equals(zone.Sport, sport, StringComparison.OrdinalIgnoreCase))
            ?? zones.FirstOrDefault(zone => string.Equals(zone.Sport, "DEFAULT", StringComparison.OrdinalIgnoreCase))
            ?? zones[0];
    }

    private static List<GarminHeartRateZoneDto> BuildHeartRateZones(
        GarminHeartRateZonesResponse? boundaries,
        GarminActivityListItemResponse? activity)
    {
        if (boundaries is null || activity is null)
            return [];

        int[] floors = [boundaries.Zone1Floor, boundaries.Zone2Floor, boundaries.Zone3Floor, boundaries.Zone4Floor, boundaries.Zone5Floor];
        double?[] seconds = [activity.HrTimeInZone1, activity.HrTimeInZone2, activity.HrTimeInZone3, activity.HrTimeInZone4, activity.HrTimeInZone5];

        if (seconds.All(value => value is null))
            return [];

        return floors
            .Select((floor, index) => new GarminHeartRateZoneDto(
                Zone: index + 1,
                MinHR: floor,
                MaxHR: index < floors.Length - 1 ? floors[index + 1] - 1 : boundaries.MaxHeartRateUsed,
                Seconds: seconds[index] ?? 0))
            .ToList();
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Garmin rejected the access token; requesting a new one.")]
    private static partial void LogTokenRejected(ILogger logger);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Garmin request {Uri} failed with HTTP {StatusCode}.")]
    private static partial void LogRequestFailed(ILogger logger, string uri, int statusCode);

    private sealed record GarminActivityListItemResponse
    {
        public long ActivityId { get; init; }
        public string? ActivityName { get; init; }
        public string? StartTimeLocal { get; init; }
        public double? Distance { get; init; }
        public double? Duration { get; init; }
        public double? AverageHR { get; init; }
        public double? MaxHR { get; init; }

        [JsonPropertyName("vO2MaxValue")]
        public double? Vo2MaxValue { get; init; }

        [JsonPropertyName("hrTimeInZone_1")]
        public double? HrTimeInZone1 { get; init; }

        [JsonPropertyName("hrTimeInZone_2")]
        public double? HrTimeInZone2 { get; init; }

        [JsonPropertyName("hrTimeInZone_3")]
        public double? HrTimeInZone3 { get; init; }

        [JsonPropertyName("hrTimeInZone_4")]
        public double? HrTimeInZone4 { get; init; }

        [JsonPropertyName("hrTimeInZone_5")]
        public double? HrTimeInZone5 { get; init; }

        public GarminActivityDto ToDto() => new(
            ActivityId,
            ActivityName ?? string.Empty,
            StartTimeLocal ?? string.Empty,
            Distance,
            Duration,
            AverageHR,
            MaxHR);
    }

    private sealed record GarminActivityDetailsResponse(
        long ActivityId,
        string? ActivityName,
        string? Description,
        string? LocationName,
        [property: JsonPropertyName("activityTypeDTO")] GarminTypeKeyResponse? ActivityType,
        [property: JsonPropertyName("eventTypeDTO")] GarminTypeKeyResponse? EventType,
        [property: JsonPropertyName("summaryDTO")] GarminActivitySummaryResponse? Summary)
    {
        private const int GarminFeelStep = 25;
        private const int GarminRpeScale = 10;

        public GarminActivitySummaryDto ToSummaryDto()
        {
            var summary = Summary ?? new GarminActivitySummaryResponse();

            return new GarminActivitySummaryDto
            {
                ActivityId = ActivityId,
                ActivityName = ActivityName ?? string.Empty,
                ActivityType = ActivityType?.TypeKey,
                EventType = EventType?.TypeKey,
                Description = string.IsNullOrWhiteSpace(Description) ? null : Description.Trim(),
                LocationName = LocationName,
                StartTimeLocal = summary.StartTimeLocal ?? string.Empty,
                Distance = summary.Distance,
                Duration = summary.Duration,
                MovingDuration = summary.MovingDuration,
                ElapsedDuration = summary.ElapsedDuration,
                ElevationGain = summary.ElevationGain,
                ElevationLoss = summary.ElevationLoss,
                AverageSpeed = summary.AverageSpeed,
                AverageGradeAdjustedSpeed = summary.AvgGradeAdjustedSpeed,
                AverageHR = summary.AverageHR,
                MaxHR = summary.MaxHR,
                AverageRunCadence = summary.AverageRunCadence,
                AveragePower = summary.AveragePower,
                MaxPower = summary.MaxPower,
                NormalizedPower = summary.NormalizedPower,
                StrideLength = summary.StrideLength,
                GroundContactTime = summary.GroundContactTime,
                VerticalOscillation = summary.VerticalOscillation,
                VerticalRatio = summary.VerticalRatio,
                AerobicTrainingEffect = summary.TrainingEffect,
                AnaerobicTrainingEffect = summary.AnaerobicTrainingEffect,
                TrainingEffectLabel = summary.TrainingEffectLabel,
                TrainingLoad = summary.ActivityTrainingLoad,
                Calories = summary.Calories,
                Feel = summary.DirectWorkoutFeel / GarminFeelStep + 1,
                Rpe = summary.DirectWorkoutRpe / GarminRpeScale,
            };
        }
    }

    private sealed record GarminTypeKeyResponse(string? TypeKey);

    private sealed record GarminActivitySummaryResponse
    {
        public string? StartTimeLocal { get; init; }
        public double? Distance { get; init; }
        public double? Duration { get; init; }
        public double? MovingDuration { get; init; }
        public double? ElapsedDuration { get; init; }
        public double? ElevationGain { get; init; }
        public double? ElevationLoss { get; init; }
        public double? AverageSpeed { get; init; }
        public double? AvgGradeAdjustedSpeed { get; init; }
        public double? AverageHR { get; init; }
        public double? MaxHR { get; init; }
        public double? AverageRunCadence { get; init; }
        public double? AveragePower { get; init; }
        public double? MaxPower { get; init; }
        public double? NormalizedPower { get; init; }
        public double? StrideLength { get; init; }
        public double? GroundContactTime { get; init; }
        public double? VerticalOscillation { get; init; }
        public double? VerticalRatio { get; init; }
        public double? TrainingEffect { get; init; }
        public double? AnaerobicTrainingEffect { get; init; }
        public string? TrainingEffectLabel { get; init; }
        public double? ActivityTrainingLoad { get; init; }
        public double? Calories { get; init; }
        public int? DirectWorkoutFeel { get; init; }
        public int? DirectWorkoutRpe { get; init; }
    }

    private sealed record GarminHeartRateZonesResponse(
        string? Sport,
        int Zone1Floor,
        int Zone2Floor,
        int Zone3Floor,
        int Zone4Floor,
        int Zone5Floor,
        int MaxHeartRateUsed);
}
