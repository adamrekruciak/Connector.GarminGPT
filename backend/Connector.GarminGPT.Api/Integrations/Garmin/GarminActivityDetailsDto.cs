namespace Connector.GarminGPT.Api.Integrations.Garmin;

public sealed record GarminActivityDetailsDto(
    GarminActivitySummaryDto Summary,
    IReadOnlyList<GarminLapDto> Laps,
    IReadOnlyList<GarminHeartRateZoneDto> HeartRateZones);

public sealed record GarminActivitySummaryDto
{
    public required long ActivityId { get; init; }
    public required string ActivityName { get; init; }
    public string? ActivityType { get; init; }
    public string? EventType { get; init; }
    public string? Description { get; init; }
    public string? LocationName { get; init; }
    public required string StartTimeLocal { get; init; }
    public double? Distance { get; init; }
    public double? Duration { get; init; }
    public double? MovingDuration { get; init; }
    public double? ElapsedDuration { get; init; }
    public double? ElevationGain { get; init; }
    public double? ElevationLoss { get; init; }
    public double? AverageSpeed { get; init; }
    public double? AverageGradeAdjustedSpeed { get; init; }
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
    public double? Vo2Max { get; init; }
    public double? AerobicTrainingEffect { get; init; }
    public double? AnaerobicTrainingEffect { get; init; }
    public string? TrainingEffectLabel { get; init; }
    public double? TrainingLoad { get; init; }
    public double? Calories { get; init; }
    public int? Feel { get; init; }
    public int? Rpe { get; init; }
}

public sealed record GarminLapDto(
    int Number,
    double Distance,
    double Duration,
    double? AverageSpeed,
    int? AverageHR,
    int? MaxHR,
    double? AverageCadence,
    int? ElevationGain);

public sealed record GarminHeartRateZoneDto(
    int Zone,
    int MinHR,
    int? MaxHR,
    double Seconds);
