using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace Connector.GarminGPT.Api.Integrations.Garmin;

public static class GarminServiceCollectionExtensions
{
    public static IServiceCollection AddGarminIntegration(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services
            .AddOptions<GarminOptions>()
            .BindConfiguration(GarminOptions.SectionName)
            .ValidateDataAnnotations()
            .Validate(
                options => options.BaseUrl.IsAbsoluteUri && options.BaseUrl.AbsolutePath.EndsWith('/'),
                "Garmin BaseUrl must be an absolute URL ending with '/'.")
            .ValidateOnStart();

        services.TryAddSingleton(TimeProvider.System);

        services.AddHttpClient(GarminTokenProvider.HttpClientName, ConfigureClient);
        services.AddSingleton<IGarminTokenProvider, GarminTokenProvider>();

        services.AddHttpClient<IGarminClient, GarminClient>(ConfigureClient);

        return services;
    }

    private static void ConfigureClient(IServiceProvider services, HttpClient client)
    {
        var options = services.GetRequiredService<IOptions<GarminOptions>>().Value;

        client.BaseAddress = options.BaseUrl;
        client.Timeout = options.Timeout;
        client.DefaultRequestHeaders.Accept.ParseAdd("application/json");
    }
}
