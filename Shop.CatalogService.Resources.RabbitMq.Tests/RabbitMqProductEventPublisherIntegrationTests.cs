using System.Text.Json;
using Shop.CatalogService.Logic;
using Microsoft.Extensions.Options;
using NSubstitute;
using RabbitMQ.Client;

namespace Shop.CatalogService.Resources.RabbitMq.Tests;

public sealed class RabbitMqProductEventPublisherIntegrationTests(RabbitMqFixture rabbitMqFixture) : IClassFixture<RabbitMqFixture>
{
    private const string QueueName = "pricehistoryservice";

    [Fact]
    public async Task PublishCreatedAsync_QueueIsBoundWithPattern_DeliversMessageWithMetadata()
    {
        var expectedProduct = new Product(Guid.Parse("22222222-2222-2222-2222-222222222222"), "Kaffee", "Gemahlen", new Price(4.99m));
        var expectedEventId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var expectedMessage = new ProductCreatedMessage(expectedProduct.Id, "Kaffee", 4.99m);
        var eventIdGenerator = Substitute.For<IEventIdGenerator>();
        eventIdGenerator.Generate().Returns(expectedEventId);
        var options = Options.Create(new RabbitMqOptions { ExchangeName = "shop", ConnectionRetryDelaySeconds = 1 });
        var connectionFactory = CreateConnectionFactory();
        await using var channelProvider = new RabbitMqChannelProvider(connectionFactory, [new ExchangeDeclarationSetup(options)], options);
        await channelProvider.EnsureEstablishedAsync();
        await using var consumerConnection = await connectionFactory.CreateConnectionAsync();
        await using var consumerChannel = await consumerConnection.CreateChannelAsync();
        await consumerChannel.QueueDeclareAsync(QueueName, durable: true, exclusive: false, autoDelete: false);
        await consumerChannel.QueueBindAsync(QueueName, "shop", "product.*");
        var publisher = new RabbitMqProductEventPublisher(channelProvider, TestMappify.Create(), eventIdGenerator, TimeProvider.System, options);

        await publisher.PublishCreatedAsync(expectedProduct);

        var actualDelivery = await WaitForMessageAsync(consumerChannel);
        Assert.NotNull(actualDelivery);
        Assert.Equal(expectedEventId.ToString(), actualDelivery.BasicProperties.MessageId);
        Assert.Equal("product.created", actualDelivery.RoutingKey);
        var actualMessage = JsonSerializer.Deserialize<ProductCreatedMessage>(actualDelivery.Body.Span, JsonSerializerOptions.Web);
        Assert.Equal(expectedMessage, actualMessage);
    }

    private ConnectionFactory CreateConnectionFactory()
    {
        return new ConnectionFactory
        {
            HostName = rabbitMqFixture.Host,
            Port = rabbitMqFixture.Port,
            UserName = rabbitMqFixture.UserName,
            Password = rabbitMqFixture.Password,
            RequestedConnectionTimeout = TimeSpan.FromSeconds(5)
        };
    }

    private static async Task<BasicGetResult?> WaitForMessageAsync(IChannel channel)
    {
        for (var attempt = 0; attempt < 50; attempt++)
        {
            var result = await channel.BasicGetAsync(QueueName, autoAck: true);

            if (result is not null)
            {
                return result;
            }

            await Task.Delay(TimeSpan.FromMilliseconds(100));
        }

        return null;
    }
}
