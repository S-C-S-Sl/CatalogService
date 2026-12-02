using Microsoft.Extensions.Diagnostics.HealthChecks;
using RabbitMQ.Client;

namespace CatalogService.Resources.RabbitMq.Tests;

public sealed class RabbitMqHealthCheckIntegrationTests(RabbitMqFixture rabbitMqFixture) : IClassFixture<RabbitMqFixture>
{
    [Fact]
    public async Task CheckHealthAsync_VirtualHostExists_ReturnsHealthy()
    {
        var expectedStatus = HealthStatus.Healthy;
        var healthCheck = CreateHealthCheck(rabbitMqFixture.Port, "/");

        var actualResult = await healthCheck.CheckHealthAsync(new HealthCheckContext());

        Assert.Equal(expectedStatus, actualResult.Status);
    }

    [Fact]
    public async Task CheckHealthAsync_VirtualHostDoesNotExist_ReturnsUnhealthyWithVirtualHostMessage()
    {
        var expectedStatus = HealthStatus.Unhealthy;
        var expectedDescription = "Der Virtual Host 'gibt-es-nicht' existiert nicht";
        var healthCheck = CreateHealthCheck(rabbitMqFixture.Port, "gibt-es-nicht");

        var actualResult = await healthCheck.CheckHealthAsync(new HealthCheckContext());

        Assert.Equal(expectedStatus, actualResult.Status);
        Assert.Equal(expectedDescription, actualResult.Description);
    }

    [Fact]
    public async Task CheckHealthAsync_BrokerIsNotReachable_ReturnsUnhealthyWithNotReachableMessage()
    {
        var expectedStatus = HealthStatus.Unhealthy;
        var expectedDescription = "RabbitMQ ist nicht erreichbar";
        var healthCheck = CreateHealthCheck(port: 1, "/");

        var actualResult = await healthCheck.CheckHealthAsync(new HealthCheckContext());

        Assert.Equal(expectedStatus, actualResult.Status);
        Assert.Equal(expectedDescription, actualResult.Description);
    }

    private RabbitMqHealthCheck CreateHealthCheck(int port, string virtualHost)
    {
        var connectionFactory = new ConnectionFactory
        {
            HostName = rabbitMqFixture.Host,
            Port = port,
            VirtualHost = virtualHost,
            UserName = rabbitMqFixture.UserName,
            Password = rabbitMqFixture.Password,
            RequestedConnectionTimeout = TimeSpan.FromSeconds(5)
        };

        return new RabbitMqHealthCheck(connectionFactory);
    }
}
