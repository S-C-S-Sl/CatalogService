using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using NSubstitute;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using RabbitMQ.Client.Exceptions;

namespace Shop.CatalogService.Resources.RabbitMq.Tests;

public sealed class RabbitMqHealthCheckTests
{
    private static readonly ConnectionKey ConsumerKey = new("consumer");

    private readonly IRabbitMqConnectionStatusSource statusSource = Substitute.For<IRabbitMqConnectionStatusSource>();
    private readonly RabbitMqHealthCheck healthCheck;

    public RabbitMqHealthCheckTests()
    {
        var options = Options.Create(new RabbitMqOptions { VirtualHost = "shop" });
        healthCheck = new RabbitMqHealthCheck(statusSource, options);
    }

    [Fact]
    public async Task CheckHealthAsync_AllConnectionsAreOpen_ReturnsHealthy()
    {
        var expectedStatus = HealthStatus.Healthy;
        statusSource.GetStatuses().Returns([new ConnectionStatus(ConnectionKey.Publisher, true, null), new ConnectionStatus(ConsumerKey, true, null)]);

        var actualResult = await healthCheck.CheckHealthAsync(new HealthCheckContext());

        Assert.Equal(expectedStatus, actualResult.Status);
    }

    [Fact]
    public async Task CheckHealthAsync_NoConnectionIsKnown_ReturnsHealthy()
    {
        var expectedStatus = HealthStatus.Healthy;
        statusSource.GetStatuses().Returns([]);

        var actualResult = await healthCheck.CheckHealthAsync(new HealthCheckContext());

        Assert.Equal(expectedStatus, actualResult.Status);
    }

    [Fact]
    public async Task CheckHealthAsync_OneConnectionIsNotOpen_ReturnsUnhealthyWithNotReachableMessage()
    {
        var expectedStatus = HealthStatus.Unhealthy;
        var expectedDescription = "RabbitMQ ist nicht erreichbar";
        statusSource.GetStatuses().Returns([new ConnectionStatus(ConnectionKey.Publisher, true, null), new ConnectionStatus(ConsumerKey, false, null)]);

        var actualResult = await healthCheck.CheckHealthAsync(new HealthCheckContext());

        Assert.Equal(expectedStatus, actualResult.Status);
        Assert.Equal(expectedDescription, actualResult.Description);
    }

    [Fact]
    public async Task CheckHealthAsync_ConnectionIsOpenButLastAttemptFailed_ReturnsUnhealthy()
    {
        var expectedStatus = HealthStatus.Unhealthy;
        statusSource.GetStatuses().Returns([new ConnectionStatus(ConnectionKey.Publisher, true, new IOException("Setup failed"))]);

        var actualResult = await healthCheck.CheckHealthAsync(new HealthCheckContext());

        Assert.Equal(expectedStatus, actualResult.Status);
    }

    [Fact]
    public async Task CheckHealthAsync_VirtualHostDoesNotExist_ReturnsUnhealthyWithVirtualHostMessage()
    {
        var expectedStatus = HealthStatus.Unhealthy;
        var expectedDescription = "Der Virtual Host 'shop' existiert nicht";
        statusSource.GetStatuses().Returns([new ConnectionStatus(ConnectionKey.Publisher, false, CreateBrokerUnreachable(replyCode: 530))]);

        var actualResult = await healthCheck.CheckHealthAsync(new HealthCheckContext());

        Assert.Equal(expectedStatus, actualResult.Status);
        Assert.Equal(expectedDescription, actualResult.Description);
    }

    [Fact]
    public async Task CheckHealthAsync_AccessToVirtualHostIsRefused_ReturnsUnhealthyWithAccessMessage()
    {
        var expectedStatus = HealthStatus.Unhealthy;
        var expectedDescription = "Der Zugriff auf den Virtual Host 'shop' ist nicht erlaubt";
        statusSource.GetStatuses().Returns([new ConnectionStatus(ConnectionKey.Publisher, false, CreateBrokerUnreachable(replyCode: 403))]);

        var actualResult = await healthCheck.CheckHealthAsync(new HealthCheckContext());

        Assert.Equal(expectedStatus, actualResult.Status);
        Assert.Equal(expectedDescription, actualResult.Description);
    }

    [Fact]
    public async Task CheckHealthAsync_BrokerIsNotReachable_ReturnsUnhealthyWithNotReachableMessage()
    {
        var expectedStatus = HealthStatus.Unhealthy;
        var expectedDescription = "RabbitMQ ist nicht erreichbar";
        var failure = new BrokerUnreachableException(new IOException("Connection refused"));
        statusSource.GetStatuses().Returns([new ConnectionStatus(ConnectionKey.Publisher, false, failure)]);

        var actualResult = await healthCheck.CheckHealthAsync(new HealthCheckContext());

        Assert.Equal(expectedStatus, actualResult.Status);
        Assert.Equal(expectedDescription, actualResult.Description);
    }

    private static BrokerUnreachableException CreateBrokerUnreachable(ushort replyCode)
    {
        var shutdownEventArgs = new ShutdownEventArgs(ShutdownInitiator.Peer, replyCode, "rejected by the broker");

        return new BrokerUnreachableException(new OperationInterruptedException(shutdownEventArgs));
    }
}
