namespace Connector.GarminGPT.Api.Integrations.Garmin;

public sealed class GarminActivityDto
{
    public long ActivityId { get; set; }

    public string ActivityName { get; set; } = string.Empty;

    public string StartTimeLocal { get; set; } = string.Empty;

    public double? Distance { get; set; }

    public double? Duration { get; set; }

    public double? AverageHR { get; set; }

    public double? MaxHR { get; set; }
}