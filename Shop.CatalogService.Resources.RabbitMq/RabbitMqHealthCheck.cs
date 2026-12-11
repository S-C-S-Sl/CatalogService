using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using RabbitMQ.Client.Exceptions;

namespace Shop.CatalogService.Resources.RabbitMq;

public sealed class RabbitMqHealthCheck(IRabbitMqConnectionStatusSource statusSource, IOptions<RabbitMqOptions> options) : IHealthCheck
{
    private const ushort AccessRefusedReplyCode = 403;
    private const ushort NotAllowedReplyCode = 530;

    public Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        var unhealthyStatus = statusSource
            .GetStatuses()
            .FirstOrDefault(status => !status.IsOpen || status.LastFailure is not null);

        if (unhealthyStatus is null)
        {
            return Task.FromResult(HealthCheckResult.Healthy("RabbitMQ ist erreichbar und der Virtual Host existiert"));
        }

        return Task.FromResult(CreateUnhealthyResult(unhealthyStatus));
    }

    private HealthCheckResult CreateUnhealthyResult(ConnectionStatus status)
    {
        var virtualHost = options.Value.VirtualHost;
        var failure = status.LastFailure;
        var replyCode = failure is null ? null : FindReplyCode(failure);

        return replyCode switch
        {
            NotAllowedReplyCode => HealthCheckResult.Unhealthy($"Der Virtual Host '{virtualHost}' existiert nicht", failure),
            AccessRefusedReplyCode => HealthCheckResult.Unhealthy($"Der Zugriff auf den Virtual Host '{virtualHost}' ist nicht erlaubt", failure),
            _ => HealthCheckResult.Unhealthy("RabbitMQ ist nicht erreichbar", failure)
        };
    }

    private static ushort? FindReplyCode(Exception exception)
    {
        if (exception is OperationInterruptedException operationInterruptedException)
        {
            return operationInterruptedException.ShutdownReason?.ReplyCode;
        }

        return GetInnerExceptions(exception)
            .Select(FindReplyCode)
            .FirstOrDefault(replyCode => replyCode is not null);
    }

    private static IEnumerable<Exception> GetInnerExceptions(Exception exception)
    {
        if (exception is AggregateException aggregateException)
        {
            return aggregateException.InnerExceptions;
        }

        return exception.InnerException is null ? [] : [exception.InnerException];
    }
}
