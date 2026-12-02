using Microsoft.Extensions.Diagnostics.HealthChecks;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using RabbitMQ.Client.Exceptions;

namespace CatalogService.Resources.RabbitMq.Tests;

public sealed class RabbitMqHealthCheckTests
{
    private readonly IConnectionFactory connectionFactory = Substitute.For<IConnectionFactory>();

    public RabbitMqHealthCheckTests()
    {
        connectionFactory.VirtualHost.Returns("shop");
    }

    [Fact]
    public async Task CheckHealthAsync_ConnectionSucceeds_ReturnsHealthy()
    {
        var expectedStatus = HealthStatus.Healthy;
        ConnectWithConnection(CreateConnectionWithChannel());
        var healthCheck = new RabbitMqHealthCheck(connectionFactory);

        var actualResult = await healthCheck.CheckHealthAsync(new HealthCheckContext());

        Assert.Equal(expectedStatus, actualResult.Status);
    }

    [Fact]
    public async Task CheckHealthAsync_ChannelIsRefusedForMissingVirtualHost_ReturnsUnhealthyWithVirtualHostMessage()
    {
        var expectedStatus = HealthStatus.Unhealthy;
        var expectedDescription = "Der Virtual Host 'shop' existiert nicht";
        var connection = Substitute.For<IConnection>();
        connection.CreateChannelAsync(Arg.Any<CreateChannelOptions?>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(CreateOperationInterruptedException(replyCode: 530));
        ConnectWithConnection(connection);
        var healthCheck = new RabbitMqHealthCheck(connectionFactory);

        var actualResult = await healthCheck.CheckHealthAsync(new HealthCheckContext());

        Assert.Equal(expectedStatus, actualResult.Status);
        Assert.Equal(expectedDescription, actualResult.Description);
    }

    [Fact]
    public async Task CheckHealthAsync_VirtualHostDoesNotExist_ReturnsUnhealthyWithVirtualHostMessage()
    {
        var expectedStatus = HealthStatus.Unhealthy;
        var expectedDescription = "Der Virtual Host 'shop' existiert nicht";
        ThrowBrokerUnreachable(replyCode: 530);
        var healthCheck = new RabbitMqHealthCheck(connectionFactory);

        var actualResult = await healthCheck.CheckHealthAsync(new HealthCheckContext());

        Assert.Equal(expectedStatus, actualResult.Status);
        Assert.Equal(expectedDescription, actualResult.Description);
    }

    [Fact]
    public async Task CheckHealthAsync_AccessToVirtualHostIsRefused_ReturnsUnhealthyWithAccessMessage()
    {
        var expectedStatus = HealthStatus.Unhealthy;
        var expectedDescription = "Der Zugriff auf den Virtual Host 'shop' ist nicht erlaubt";
        ThrowBrokerUnreachable(replyCode: 403);
        var healthCheck = new RabbitMqHealthCheck(connectionFactory);

        var actualResult = await healthCheck.CheckHealthAsync(new HealthCheckContext());

        Assert.Equal(expectedStatus, actualResult.Status);
        Assert.Equal(expectedDescription, actualResult.Description);
    }

    [Fact]
    public async Task CheckHealthAsync_BrokerIsNotReachable_ReturnsUnhealthyWithNotReachableMessage()
    {
        var expectedStatus = HealthStatus.Unhealthy;
        var expectedDescription = "RabbitMQ ist nicht erreichbar";
        connectionFactory.CreateConnectionAsync(Arg.Any<CancellationToken>())
            .ThrowsAsync(new BrokerUnreachableException(new IOException("Verbindung abgelehnt")));
        var healthCheck = new RabbitMqHealthCheck(connectionFactory);

        var actualResult = await healthCheck.CheckHealthAsync(new HealthCheckContext());

        Assert.Equal(expectedStatus, actualResult.Status);
        Assert.Equal(expectedDescription, actualResult.Description);
    }

    [Fact]
    public async Task CheckHealthAsync_CheckIsCancelled_ThrowsException()
    {
        connectionFactory.CreateConnectionAsync(Arg.Any<CancellationToken>()).ThrowsAsync(new OperationCanceledException());
        var healthCheck = new RabbitMqHealthCheck(connectionFactory);

        await Assert.ThrowsAsync<OperationCanceledException>(() => healthCheck.CheckHealthAsync(new HealthCheckContext()));
    }

    private static IConnection CreateConnectionWithChannel()
    {
        var connection = Substitute.For<IConnection>();
        connection.CreateChannelAsync(Arg.Any<CreateChannelOptions?>(), Arg.Any<CancellationToken>())
            .Returns(Substitute.For<IChannel>());

        return connection;
    }

    private void ConnectWithConnection(IConnection connection)
    {
        connectionFactory.CreateConnectionAsync(Arg.Any<CancellationToken>()).Returns(connection);
    }

    private static OperationInterruptedException CreateOperationInterruptedException(ushort replyCode)
    {
        var shutdownEventArgs = new ShutdownEventArgs(ShutdownInitiator.Peer, replyCode, "vom Broker abgelehnt");

        return new OperationInterruptedException(shutdownEventArgs);
    }

    private void ThrowBrokerUnreachable(ushort replyCode)
    {
        var brokerUnreachableException = new BrokerUnreachableException(CreateOperationInterruptedException(replyCode));
        connectionFactory.CreateConnectionAsync(Arg.Any<CancellationToken>()).ThrowsAsync(brokerUnreachableException);
    }
}
