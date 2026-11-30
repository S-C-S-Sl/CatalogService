using Serilog.Events;

namespace CatalogService.Api;

/// <summary>Bestimmt, mit welchem Level ein Aufruf im Protokoll erscheint.</summary>
public static class RequestLogLevel
{
    private static readonly PathString HealthCheckPath = new("/health");

    public static LogEventLevel Select(HttpContext httpContext, double elapsedMilliseconds, Exception? exception)
    {
        var isHealthCheck = httpContext.Request.Path.StartsWithSegments(HealthCheckPath);

        if (exception is not null)
        {
            return LogEventLevel.Error;
        }

        if (httpContext.Response.StatusCode >= StatusCodes.Status500InternalServerError)
        {
            return isHealthCheck ? LogEventLevel.Warning : LogEventLevel.Error;
        }

        return isHealthCheck ? LogEventLevel.Verbose : LogEventLevel.Information;
    }
}
