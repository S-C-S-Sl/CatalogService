using System.Diagnostics;
using System.Text.Json;
using Shop.CatalogService.Logic;
using Microsoft.Extensions.Options;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using RabbitMQ.Client;

namespace Shop.CatalogService.Resources.RabbitMq.Tests;

public sealed class RabbitMqProductEventPublisherTests
{
    private static readonly Guid EventId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly DateTimeOffset OccurredAt = new(2026, 12, 4, 10, 30, 0, TimeSpan.Zero);

    private readonly IRabbitMqChannelProvider channelProvider = Substitute.For<IRabbitMqChannelProvider>();
    private readonly IChannelLease channelLease = Substitute.For<IChannelLease>();
    private readonly IChannel channel = Substitute.For<IChannel>();
    private readonly IEventIdGenerator eventIdGenerator = Substitute.For<IEventIdGenerator>();
    private readonly Product product = new(Guid.Parse("22222222-2222-2222-2222-222222222222"), "Kaffee", "Gemahlen", new Price(4.99m));
    private string? publishedExchange;
    private string? publishedRoutingKey;
    private BasicProperties? publishedProperties;
    private byte[]? publishedBody;

    public RabbitMqProductEventPublisherTests()
    {
        Activity.Current = null;
        eventIdGenerator.Generate().Returns(EventId);
        channelLease.Channel.Returns(channel);
        channelProvider.AcquireAsync(Arg.Any<ConnectionKey>(), Arg.Any<CancellationToken>()).Returns(channelLease);
        channel.BasicPublishAsync(
                Arg.Do<string>(exchange => publishedExchange = exchange),
                Arg.Do<string>(routingKey => publishedRoutingKey = routingKey),
                Arg.Any<bool>(),
                Arg.Do<BasicProperties>(properties => publishedProperties = properties),
                Arg.Do<ReadOnlyMemory<byte>>(body => publishedBody = body.ToArray()),
                Arg.Any<CancellationToken>())
            .Returns(ValueTask.CompletedTask);
    }

    [Fact]
    public async Task PublishCreatedAsync_ChannelIsAvailable_PublishesToExchangeWithRoutingKey()
    {
        var expectedExchange = "shop";
        var expectedRoutingKey = "product.created";
        var publisher = CreatePublisher();

        await publisher.PublishCreatedAsync(product);

        Assert.Equal(expectedExchange, publishedExchange);
        Assert.Equal(expectedRoutingKey, publishedRoutingKey);
    }

    [Fact]
    public async Task PublishCreatedAsync_ChannelIsAvailable_SetsMessageProperties()
    {
        var expectedMessageId = EventId.ToString();
        var expectedType = "product.created";
        var expectedContentType = "application/json";
        var expectedDeliveryMode = DeliveryModes.Persistent;
        var expectedTimestamp = OccurredAt.ToUnixTimeSeconds();
        var expectedSchemaVersion = 1;
        var publisher = CreatePublisher();

        await publisher.PublishCreatedAsync(product);

        Assert.NotNull(publishedProperties);
        Assert.Equal(expectedMessageId, publishedProperties.MessageId);
        Assert.Equal(expectedType, publishedProperties.Type);
        Assert.Equal(expectedContentType, publishedProperties.ContentType);
        Assert.Equal(expectedDeliveryMode, publishedProperties.DeliveryMode);
        Assert.Equal(expectedTimestamp, publishedProperties.Timestamp.UnixTime);
        Assert.Equal(expectedSchemaVersion, publishedProperties.Headers?["schemaVersion"]);
    }

    [Fact]
    public async Task PublishCreatedAsync_ChannelIsAvailable_BodyContainsIdNameAndPrice()
    {
        var expectedMessage = new ProductCreatedMessage(product.Id, "Kaffee", 4.99m);
        var publisher = CreatePublisher();

        await publisher.PublishCreatedAsync(product);

        Assert.NotNull(publishedBody);
        var actualMessage = JsonSerializer.Deserialize<ProductCreatedMessage>(publishedBody, JsonSerializerOptions.Web);
        Assert.Equal(expectedMessage, actualMessage);
    }

    [Fact]
    public async Task PublishCreatedAsync_ActivityIsRunning_SetsTraceparentHeader()
    {
        using var activity = new Activity("Anfrage").Start();
        var expectedTraceparent = activity.Id;
        var publisher = CreatePublisher();

        await publisher.PublishCreatedAsync(product);

        Assert.NotNull(publishedProperties);
        Assert.Equal(expectedTraceparent, publishedProperties.Headers?["traceparent"]);
    }

    [Fact]
    public async Task PublishCreatedAsync_NoActivityIsRunning_SetsNoTraceparentHeader()
    {
        var publisher = CreatePublisher();

        await publisher.PublishCreatedAsync(product);

        Assert.NotNull(publishedProperties);
        Assert.False(publishedProperties.Headers?.ContainsKey("traceparent"));
    }

    [Fact]
    public async Task PublishCreatedAsync_ChannelIsNotAvailable_DoesNotThrowException()
    {
        channelProvider.AcquireAsync(Arg.Any<ConnectionKey>(), Arg.Any<CancellationToken>()).ThrowsAsync(new ChannelUnavailableException("No channel"));
        var publisher = CreatePublisher();

        var actualException = await Record.ExceptionAsync(() => publisher.PublishCreatedAsync(product));

        Assert.Null(actualException);
        Assert.Null(publishedProperties);
    }

    [Fact]
    public async Task PublishCreatedAsync_ChannelIsNotGivenInTime_DoesNotThrowException()
    {
        channelProvider.AcquireAsync(Arg.Any<ConnectionKey>(), Arg.Any<CancellationToken>())
            .Returns(call => WaitForeverAsync(call.Arg<CancellationToken>()));
        var publisher = CreatePublisher(publishTimeoutSeconds: 1);

        var actualException = await Record.ExceptionAsync(() => publisher.PublishCreatedAsync(product));

        Assert.Null(actualException);
        Assert.Null(publishedProperties);
    }

    [Fact]
    public async Task PublishCreatedAsync_ChannelIsAvailable_ReturnsTheChannelAfterPublishing()
    {
        var publisher = CreatePublisher();

        await publisher.PublishCreatedAsync(product);

        await channelLease.Received(1).DisposeAsync();
    }

    [Fact]
    public async Task PublishCreatedAsync_PublishingFails_ReturnsTheChannel()
    {
        channel.BasicPublishAsync(
                Arg.Any<string>(),
                Arg.Any<string>(),
                Arg.Any<bool>(),
                Arg.Any<BasicProperties>(),
                Arg.Any<ReadOnlyMemory<byte>>(),
                Arg.Any<CancellationToken>())
            .ThrowsAsync(new IOException("Connection aborted"));
        var publisher = CreatePublisher();

        await publisher.PublishCreatedAsync(product);

        await channelLease.Received(1).DisposeAsync();
    }

    [Fact]
    public async Task PublishCreatedAsync_PublishingFails_DoesNotThrowException()
    {
        channel.BasicPublishAsync(
                Arg.Any<string>(),
                Arg.Any<string>(),
                Arg.Any<bool>(),
                Arg.Any<BasicProperties>(),
                Arg.Any<ReadOnlyMemory<byte>>(),
                Arg.Any<CancellationToken>())
            .ThrowsAsync(new IOException("Connection aborted"));
        var publisher = CreatePublisher();

        var actualException = await Record.ExceptionAsync(() => publisher.PublishCreatedAsync(product));

        Assert.Null(actualException);
    }

    private async Task<IChannelLease> WaitForeverAsync(CancellationToken cancellationToken)
    {
        await Task.Delay(Timeout.Infinite, cancellationToken);

        return channelLease;
    }

    private RabbitMqProductEventPublisher CreatePublisher(int publishTimeoutSeconds = 5)
    {
        var options = Options.Create(new RabbitMqOptions { ExchangeName = "shop", PublishTimeoutSeconds = publishTimeoutSeconds });

        return new RabbitMqProductEventPublisher(channelProvider, TestMappify.Create(), eventIdGenerator, new FixedTimeProvider(OccurredAt), options);
    }
}
