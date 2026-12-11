using System.Diagnostics;
using System.Text.Json;
using Shop.CatalogService.Logic;
using Mappify;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using Serilog;

namespace Shop.CatalogService.Resources.RabbitMq;

public sealed class RabbitMqProductEventPublisher(
    IRabbitMqChannelProvider channelProvider,
    IMappify mappify,
    IEventIdGenerator eventIdGenerator,
    TimeProvider timeProvider,
    IOptions<RabbitMqOptions> options) : IProductEventPublisher
{
    public const string ProductCreatedEventType = "product.created";
    public const int SchemaVersion = 1;

    private static readonly ILogger Logger = Log.ForContext<RabbitMqProductEventPublisher>();

    public async Task PublishCreatedAsync(Product product, CancellationToken cancellationToken = default)
    {
        var eventId = eventIdGenerator.Generate();

        try
        {
            await PublishAsync(product, eventId, cancellationToken);
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            Logger.Error(exception, "Event {EventId} {EventType} for product {ProductId} could not be published and is lost", eventId, ProductCreatedEventType, product.Id);
        }
    }

    private async Task PublishAsync(Product product, Guid eventId, CancellationToken cancellationToken)
    {
        var properties = CreateProperties(eventId);
        var body = JsonSerializer.SerializeToUtf8Bytes(mappify.Map<ProductCreatedMessage>(product), JsonSerializerOptions.Web);

        using var timeoutSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutSource.CancelAfter(TimeSpan.FromSeconds(options.Value.PublishTimeoutSeconds));

        await using var channelLease = await channelProvider.AcquireAsync(ConnectionKey.Publisher, timeoutSource.Token);
        await channelLease.Channel.BasicPublishAsync(options.Value.ExchangeName, ProductCreatedEventType, mandatory: false, properties, body, timeoutSource.Token);

        Logger.Information("Event {EventId} {EventType} for product {ProductId} published", eventId, ProductCreatedEventType, product.Id);
    }

    private BasicProperties CreateProperties(Guid eventId)
    {
        return new BasicProperties
        {
            MessageId = eventId.ToString(),
            Type = ProductCreatedEventType,
            Timestamp = new AmqpTimestamp(timeProvider.GetUtcNow().ToUnixTimeSeconds()),
            ContentType = "application/json",
            DeliveryMode = DeliveryModes.Persistent,
            Headers = CreateHeaders()
        };
    }

    private static Dictionary<string, object?> CreateHeaders()
    {
        var headers = new Dictionary<string, object?> { ["schemaVersion"] = SchemaVersion };
        var currentActivity = Activity.Current;

        if (currentActivity is { IdFormat: ActivityIdFormat.W3C })
        {
            headers["traceparent"] = currentActivity.Id;
        }

        return headers;
    }
}
