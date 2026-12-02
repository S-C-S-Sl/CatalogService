using Microsoft.Extensions.Diagnostics.HealthChecks;
using RabbitMQ.Client;
using RabbitMQ.Client.Exceptions;

namespace CatalogService.Resources.RabbitMq;

public sealed class RabbitMqHealthCheck(IConnectionFactory connectionFactory) : IHealthCheck
{
    private const ushort AccessRefusedReplyCode = 403;
    private const ushort NotAllowedReplyCode = 530;

    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            await using var connection = await connectionFactory.CreateConnectionAsync(cancellationToken);
            await using var channel = await connection.CreateChannelAsync(cancellationToken: cancellationToken);

            return HealthCheckResult.Healthy("RabbitMQ ist erreichbar und der Virtual Host existiert");
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            return CreateUnhealthyResult(exception);
        }
    }

    private HealthCheckResult CreateUnhealthyResult(Exception exception)
    {
        var virtualHost = connectionFactory.VirtualHost;

        return FindReplyCode(exception) switch
        {
            NotAllowedReplyCode => HealthCheckResult.Unhealthy($"Der Virtual Host '{virtualHost}' existiert nicht", exception),
            AccessRefusedReplyCode => HealthCheckResult.Unhealthy($"Der Zugriff auf den Virtual Host '{virtualHost}' ist nicht erlaubt", exception),
            _ => HealthCheckResult.Unhealthy("RabbitMQ ist nicht erreichbar", exception)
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
