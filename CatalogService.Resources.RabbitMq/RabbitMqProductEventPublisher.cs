using System.Diagnostics;
using System.Text.Json;
using CatalogService.Logic;
using Mappify;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using Serilog;

namespace CatalogService.Resources.RabbitMq;

public sealed class RabbitMqProductEventPublisher(
    IPublisherChannelSource channelSource,
    IMappify mappify,
    IEventIdGenerator eventIdGenerator,
    TimeProvider timeProvider,
    IOptions<RabbitMqOptions> options) : IProductEventPublisher
{
    public const string ProductCreatedEventType = "product.created";
    public const int SchemaVersion = 1;

    private static readonly ILogger Logger = Log.ForContext<RabbitMqProductEventPublisher>();

    private readonly SemaphoreSlim publishLock = new(1, 1);

    public async Task PublishCreatedAsync(Product product, CancellationToken cancellationToken = default)
    {
        var eventId = eventIdGenerator.Generate();

        try
        {
            await PublishAsync(product, eventId, cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            Logger.Error(exception, "Ereignis {EventId} {EventType} für Produkt {ProductId} konnte nicht veröffentlicht werden und geht verloren", eventId, ProductCreatedEventType, product.Id);
        }
    }

    private async Task PublishAsync(Product product, Guid eventId, CancellationToken cancellationToken)
    {
        var channel = channelSource.Channel;

        if (channel is null)
        {
            Logger.Error("Ereignis {EventId} {EventType} für Produkt {ProductId} geht verloren: Es besteht noch keine Verbindung zu RabbitMQ", eventId, ProductCreatedEventType, product.Id);

            return;
        }

        var properties = CreateProperties(eventId);
        var body = JsonSerializer.SerializeToUtf8Bytes(mappify.Map<ProductCreatedMessage>(product), JsonSerializerOptions.Web);

        await publishLock.WaitAsync(cancellationToken);

        try
        {
            await channel.BasicPublishAsync(options.Value.ExchangeName, ProductCreatedEventType, mandatory: false, properties, body, cancellationToken);
        }
        finally
        {
            publishLock.Release();
        }

        Logger.Information("Ereignis {EventId} {EventType} für Produkt {ProductId} veröffentlicht", eventId, ProductCreatedEventType, product.Id);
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
