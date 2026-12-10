using System.Net;
using Connector.GarminGPT.Api.Integrations.Garmin;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace Connector.GarminGPT.Api.ErrorHandling;

public sealed partial class GarminApiExceptionHandler(
    IProblemDetailsService problemDetailsService,
    ILogger<GarminApiExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        if (exception is not GarminApiException garminException)
            return false;

        LogGarminFailure(logger, garminException, (int?)garminException.StatusCode);

        var (status, title) = garminException.StatusCode == HttpStatusCode.NotFound
            ? (StatusCodes.Status404NotFound, "Garmin resource was not found.")
            : (StatusCodes.Status502BadGateway, "Garmin Connect is unavailable.");

        httpContext.Response.StatusCode = status;

        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails = new ProblemDetails
            {
                Status = status,
                Title = title,
                Detail = garminException.Message,
            },
        }).ConfigureAwait(false);
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Garmin API call failed (upstream status: {StatusCode}).")]
    private static partial void LogGarminFailure(ILogger logger, Exception exception, int? statusCode);
}
