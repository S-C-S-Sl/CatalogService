using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;

namespace Shop.CatalogService.Resources.RabbitMq.Tests;

public sealed class RabbitMqHealthCheckIntegrationTests(RabbitMqFixture rabbitMqFixture) : IClassFixture<RabbitMqFixture>
{
    [Fact]
    public async Task CheckHealthAsync_VirtualHostExists_ReturnsHealthy()
    {
        var expectedStatus = HealthStatus.Healthy;
        var healthCheck = await CreateHealthCheckAsync(rabbitMqFixture.Port, "/");

        var actualResult = await healthCheck.CheckHealthAsync(new HealthCheckContext());

        Assert.Equal(expectedStatus, actualResult.Status);
    }

    [Fact]
    public async Task CheckHealthAsync_VirtualHostDoesNotExist_ReturnsUnhealthyWithVirtualHostMessage()
    {
        var expectedStatus = HealthStatus.Unhealthy;
        var expectedDescription = "Der Virtual Host 'gibt-es-nicht' existiert nicht";
        var healthCheck = await CreateHealthCheckAsync(rabbitMqFixture.Port, "gibt-es-nicht");

        var actualResult = await healthCheck.CheckHealthAsync(new HealthCheckContext());

        Assert.Equal(expectedStatus, actualResult.Status);
        Assert.Equal(expectedDescription, actualResult.Description);
    }

    [Fact]
    public async Task CheckHealthAsync_BrokerIsNotReachable_ReturnsUnhealthyWithNotReachableMessage()
    {
        var expectedStatus = HealthStatus.Unhealthy;
        var expectedDescription = "RabbitMQ ist nicht erreichbar";
        var healthCheck = await CreateHealthCheckAsync(port: 1, "/");

        var actualResult = await healthCheck.CheckHealthAsync(new HealthCheckContext());

        Assert.Equal(expectedStatus, actualResult.Status);
        Assert.Equal(expectedDescription, actualResult.Description);
    }

    private async Task<RabbitMqHealthCheck> CreateHealthCheckAsync(int port, string virtualHost)
    {
        var options = Options.Create(new RabbitMqOptions { VirtualHost = virtualHost });
        var connectionFactory = new ConnectionFactory
        {
            HostName = rabbitMqFixture.Host,
            Port = port,
            VirtualHost = virtualHost,
            UserName = rabbitMqFixture.UserName,
            Password = rabbitMqFixture.Password,
            ClientProvidedName = "Test",
            RequestedConnectionTimeout = TimeSpan.FromSeconds(5)
        };
        var provider = new RabbitMqChannelProvider(connectionFactory, [new ExchangeDeclarationSetup(options)], options);
        await provider.EnsureEstablishedAsync();

        return new RabbitMqHealthCheck(provider, options);
    }
}
