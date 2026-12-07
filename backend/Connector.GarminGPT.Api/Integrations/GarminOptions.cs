namespace Connector.GarminGPT.Api.Integrations.Garmin;

public sealed class GarminOptions
{
    public const string SectionName = "Garmin";

    public string ApiKey { get; set; } = string.Empty;

    public string BaseUrl { get; set; } =
        "https://personal.connectapi.garmin.com/";
}