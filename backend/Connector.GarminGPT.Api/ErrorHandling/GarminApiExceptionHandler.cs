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

        httpContext.Response.StatusCode = StatusCodes.Status502BadGateway;

        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails = new ProblemDetails
            {
                Status = StatusCodes.Status502BadGateway,
                Title = "Garmin Connect is unavailable.",
                Detail = garminException.Message,
            },
        }).ConfigureAwait(false);
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Garmin API call failed (upstream status: {StatusCode}).")]
    private static partial void LogGarminFailure(ILogger logger, Exception exception, int? statusCode);
}
