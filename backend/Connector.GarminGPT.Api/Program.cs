using Connector.GarminGPT.Api.ErrorHandling;
using Connector.GarminGPT.Api.Integrations.Garmin;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GarminApiExceptionHandler>();

builder.Services.AddGarminIntegration();

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}
else
{
    // Not in Development: the Vite proxy calls the HTTP endpoint and a redirect would break it.
    app.UseHsts();
    app.UseHttpsRedirection();
}

app.MapControllers();

await app.RunAsync();
