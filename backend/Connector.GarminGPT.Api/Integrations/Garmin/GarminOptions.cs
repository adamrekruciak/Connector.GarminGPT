using System.ComponentModel.DataAnnotations;

namespace Connector.GarminGPT.Api.Integrations.Garmin;

public sealed class GarminOptions
{
    public const string SectionName = "Garmin";

    [Required(AllowEmptyStrings = false, ErrorMessage = "Garmin API key is required.")]
    public string ApiKey { get; set; } = string.Empty;

    [Required]
    public Uri BaseUrl { get; set; } = new("https://personal.connectapi.garmin.com/");

    [Range(typeof(TimeSpan), "00:00:01", "00:05:00")]
    public TimeSpan Timeout { get; set; } = TimeSpan.FromSeconds(30);
}
