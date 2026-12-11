using Microsoft.Extensions.Options;
using RabbitMQ.Client;

namespace Shop.CatalogService.Resources.RabbitMq.Tests;

public sealed class RabbitMqChannelProviderIntegrationTests(RabbitMqFixture rabbitMqFixture) : IClassFixture<RabbitMqFixture>
{
    [Fact]
    public async Task AcquireAsync_ExchangeWasDeletedAndBrokerClosedTheChannel_ProvidesNewChannelWithDeclaredExchange()
    {
        var expectedExchangeName = "shop";
        var options = Options.Create(new RabbitMqOptions { ExchangeName = expectedExchangeName });
        var connectionFactory = CreateConnectionFactory();
        await using var provider = new RabbitMqChannelProvider(connectionFactory, [new ExchangeDeclarationSetup(options)], options);
        await provider.EnsureEstablishedAsync();
        await DeleteExchangeAsync(connectionFactory, expectedExchangeName);
        var brokenLease = await provider.AcquireAsync(ConnectionKey.Publisher);
        await brokenLease.Channel.BasicPublishAsync(expectedExchangeName, "product.created", mandatory: false, new BasicProperties(), ReadOnlyMemory<byte>.Empty);
        await WaitUntilClosedAsync(brokenLease.Channel);
        await brokenLease.DisposeAsync();

        await using var actualLease = await provider.AcquireAsync(ConnectionKey.Publisher);

        Assert.NotSame(brokenLease.Channel, actualLease.Channel);
        Assert.True(actualLease.Channel.IsOpen);
        await AssertExchangeExistsAsync(connectionFactory, expectedExchangeName);
    }

    private ConnectionFactory CreateConnectionFactory()
    {
        return new ConnectionFactory
        {
            HostName = rabbitMqFixture.Host,
            Port = rabbitMqFixture.Port,
            UserName = rabbitMqFixture.UserName,
            Password = rabbitMqFixture.Password,
            ClientProvidedName = "Test",
            RequestedConnectionTimeout = TimeSpan.FromSeconds(5)
        };
    }

    private static async Task DeleteExchangeAsync(IConnectionFactory connectionFactory, string exchangeName)
    {
        await using var connection = await connectionFactory.CreateConnectionAsync();
        await using var channel = await connection.CreateChannelAsync();
        await channel.ExchangeDeleteAsync(exchangeName);
    }

    private static async Task AssertExchangeExistsAsync(IConnectionFactory connectionFactory, string exchangeName)
    {
        await using var connection = await connectionFactory.CreateConnectionAsync();
        await using var channel = await connection.CreateChannelAsync();
        await channel.ExchangeDeclarePassiveAsync(exchangeName);
    }

    private static async Task WaitUntilClosedAsync(IChannel channel)
    {
        for (var attempt = 0; attempt < 50 && channel.IsOpen; attempt++)
        {
            await Task.Delay(TimeSpan.FromMilliseconds(100));
        }
    }
}
