using Microsoft.Extensions.Options;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using RabbitMQ.Client;
using RabbitMQ.Client.Exceptions;

namespace CatalogService.Resources.RabbitMq.Tests;

public sealed class PublisherChannelInitializerTests
{
    private readonly IConnectionFactory connectionFactory = Substitute.For<IConnectionFactory>();
    private readonly IConnection connection = Substitute.For<IConnection>();
    private readonly IChannel channel = Substitute.For<IChannel>();

    public PublisherChannelInitializerTests()
    {
        connection.CreateChannelAsync(Arg.Any<CreateChannelOptions?>(), Arg.Any<CancellationToken>()).Returns(channel);
    }

    [Fact]
    public async Task StartAsync_BrokerIsReachable_ProvidesChannelWithDeclaredExchange()
    {
        connectionFactory.CreateConnectionAsync(Arg.Any<CancellationToken>()).Returns(connection);
        var initializer = CreateInitializer();

        await initializer.StartAsync(CancellationToken.None);
        var actualChannel = await WaitForChannelAsync(initializer);
        await initializer.StopAsync(CancellationToken.None);

        Assert.Same(channel, actualChannel);
        await channel.Received(1).ExchangeDeclareAsync(
            Arg.Is<string>(name => name == "shop"),
            Arg.Is<string>(type => type == ExchangeType.Topic),
            Arg.Is<bool>(durable => durable),
            Arg.Is<bool>(autoDelete => !autoDelete),
            Arg.Any<IDictionary<string, object?>?>(),
            Arg.Any<bool>(),
            Arg.Any<bool>(),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task StartAsync_BrokerIsNotReachableAtFirst_ProvidesChannelAfterRetry()
    {
        connectionFactory.CreateConnectionAsync(Arg.Any<CancellationToken>())
            .Returns(
                _ => throw new BrokerUnreachableException(new IOException("Verbindung abgelehnt")),
                _ => Task.FromResult(connection));
        var initializer = CreateInitializer();

        await initializer.StartAsync(CancellationToken.None);
        var actualChannel = await WaitForChannelAsync(initializer);
        await initializer.StopAsync(CancellationToken.None);

        Assert.Same(channel, actualChannel);
        await connectionFactory.Received(2).CreateConnectionAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task StartAsync_ExchangeCannotBeDeclared_ClosesTheConnectionAndRetries()
    {
        connectionFactory.CreateConnectionAsync(Arg.Any<CancellationToken>()).Returns(connection);
        channel.ExchangeDeclareAsync(
                Arg.Any<string>(),
                Arg.Any<string>(),
                Arg.Any<bool>(),
                Arg.Any<bool>(),
                Arg.Any<IDictionary<string, object?>?>(),
                Arg.Any<bool>(),
                Arg.Any<bool>(),
                Arg.Any<CancellationToken>())
            .ThrowsAsync(new IOException("Exchange nicht anlegbar"));
        var initializer = CreateInitializer();

        await initializer.StartAsync(CancellationToken.None);
        await Task.Delay(TimeSpan.FromMilliseconds(500));
        await initializer.StopAsync(CancellationToken.None);

        Assert.Null(initializer.Channel);
        await connection.Received(1).DisposeAsync();
    }

    private PublisherChannelInitializer CreateInitializer()
    {
        var options = Options.Create(new RabbitMqOptions { ExchangeName = "shop", ConnectionRetryDelaySeconds = 1 });

        return new PublisherChannelInitializer(connectionFactory, options);
    }

    private static async Task<IChannel?> WaitForChannelAsync(PublisherChannelInitializer initializer)
    {
        for (var attempt = 0; attempt < 100 && initializer.Channel is null; attempt++)
        {
            await Task.Delay(TimeSpan.FromMilliseconds(100));
        }

        return initializer.Channel;
    }
}
