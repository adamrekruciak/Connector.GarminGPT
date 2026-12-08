using System.Net;

namespace Connector.GarminGPT.Api.Integrations.Garmin;

public sealed class GarminApiException : Exception
{
    public GarminApiException()
    {
    }

    public GarminApiException(string message)
        : base(message)
    {
    }

    public GarminApiException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    public GarminApiException(string message, HttpStatusCode statusCode)
        : base(message)
    {
        StatusCode = statusCode;
    }

    public HttpStatusCode? StatusCode { get; }
}
