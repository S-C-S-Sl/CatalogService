using Microsoft.AspNetCore.Http;
using Serilog.Events;

namespace CatalogService.Api.Tests;

public sealed class RequestLogLevelTests
{
    [Theory]
    [InlineData("/api/catalog/v1/products", StatusCodes.Status200OK, LogEventLevel.Information)]
    [InlineData("/api/catalog/v1/products", StatusCodes.Status404NotFound, LogEventLevel.Information)]
    [InlineData("/api/catalog/v1/products", StatusCodes.Status500InternalServerError, LogEventLevel.Error)]
    [InlineData("/health/live", StatusCodes.Status200OK, LogEventLevel.Verbose)]
    [InlineData("/health/ready", StatusCodes.Status200OK, LogEventLevel.Verbose)]
    [InlineData("/health/ready", StatusCodes.Status503ServiceUnavailable, LogEventLevel.Warning)]
    public void Select_RequestWithoutException_ReturnsLevelForPathAndStatus(string path, int statusCode, LogEventLevel expectedLevel)
    {
        var httpContext = CreateHttpContext(path, statusCode);

        var actualLevel = RequestLogLevel.Select(httpContext, elapsedMilliseconds: 1, exception: null);

        Assert.Equal(expectedLevel, actualLevel);
    }

    [Theory]
    [InlineData("/api/catalog/v1/products")]
    [InlineData("/health/ready")]
    public void Select_RequestEndedWithException_ReturnsError(string path)
    {
        var expectedLevel = LogEventLevel.Error;
        var httpContext = CreateHttpContext(path, StatusCodes.Status200OK);

        var actualLevel = RequestLogLevel.Select(httpContext, elapsedMilliseconds: 1, exception: new InvalidOperationException());

        Assert.Equal(expectedLevel, actualLevel);
    }

    private static DefaultHttpContext CreateHttpContext(string path, int statusCode)
    {
        var httpContext = new DefaultHttpContext();
        httpContext.Request.Path = path;
        httpContext.Response.StatusCode = statusCode;

        return httpContext;
    }
}
