using Connector.GarminGPT.Api.Integrations.Garmin;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);

// Controllers and OpenAPI
builder.Services.AddControllers();
builder.Services.AddOpenApi();

// Garmin configuration
builder.Services
    .AddOptions<GarminOptions>()
    .BindConfiguration(GarminOptions.SectionName)
    .Validate(
        options => !string.IsNullOrWhiteSpace(options.ApiKey),
        "Garmin API key is required.")
    .ValidateOnStart();

// Garmin HTTP client
builder.Services.AddHttpClient("Garmin", (services, client) =>
{
    var options = services
        .GetRequiredService<IOptions<GarminOptions>>().Value;

    client.BaseAddress = new Uri(options.BaseUrl);
    client.Timeout = TimeSpan.FromSeconds(30);
});

// Garmin services
builder.Services.AddSingleton<GarminTokenProvider>();
builder.Services.AddScoped<IGarminClient, GarminClient>();

var app = builder.Build();

// Configure the HTTP request pipeline
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();