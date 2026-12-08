namespace Connector.GarminGPT.Api.Integrations.Garmin;

public sealed record GarminActivityDto(
    long ActivityId,
    string ActivityName,
    string StartTimeLocal,
    double? Distance,
    double? Duration,
    double? AverageHR,
    double? MaxHR);
