using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using Serilog;

namespace CatalogService.Resources.RabbitMq;

public sealed class PublisherChannelInitializer(IConnectionFactory connectionFactory, IOptions<RabbitMqOptions> options)
    : BackgroundService, IPublisherChannelSource
{
    private static readonly ILogger Logger = Log.ForContext<PublisherChannelInitializer>();

    private IConnection? connection;
    private volatile IChannel? channel;

    public IChannel? Channel
    {
        get
        {
            return channel;
        }
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        await base.StopAsync(cancellationToken);

        if (connection is not null)
        {
            await connection.DisposeAsync();
        }
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (channel is null)
        {
            await TryEstablishChannelAsync(stoppingToken);
        }
    }

    private async Task TryEstablishChannelAsync(CancellationToken cancellationToken)
    {
        try
        {
            await EstablishChannelAsync(cancellationToken);
            Logger.Information("Exchange {ExchangeName} ist angelegt, Ereignisse können veröffentlicht werden", options.Value.ExchangeName);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            var retryDelay = TimeSpan.FromSeconds(options.Value.ConnectionRetryDelaySeconds);
            Logger.Warning(exception, "RabbitMQ ist nicht bereit, neuer Versuch in {RetryDelaySeconds} Sekunden", retryDelay.TotalSeconds);
            await Task.Delay(retryDelay, cancellationToken);
        }
    }

    private async Task EstablishChannelAsync(CancellationToken cancellationToken)
    {
        var newConnection = await connectionFactory.CreateConnectionAsync(cancellationToken);

        try
        {
            var newChannel = await CreatePublisherChannelAsync(newConnection, cancellationToken);
            connection = newConnection;
            channel = newChannel;
        }
        catch
        {
            await newConnection.DisposeAsync();
            throw;
        }
    }

    private async Task<IChannel> CreatePublisherChannelAsync(IConnection newConnection, CancellationToken cancellationToken)
    {
        var channelOptions = new CreateChannelOptions(publisherConfirmationsEnabled: true, publisherConfirmationTrackingEnabled: false);
        var newChannel = await newConnection.CreateChannelAsync(channelOptions, cancellationToken);
        newChannel.BasicAcksAsync += LogConfirmation;
        newChannel.BasicNacksAsync += LogRejection;
        await newChannel.ExchangeDeclareAsync(options.Value.ExchangeName, ExchangeType.Topic, durable: true, cancellationToken: cancellationToken);

        return newChannel;
    }

    private static Task LogConfirmation(object sender, BasicAckEventArgs eventArguments)
    {
        Logger.Debug("RabbitMQ hat Ereignisse bis Sequenznummer {DeliveryTag} bestätigt", eventArguments.DeliveryTag);

        return Task.CompletedTask;
    }

    private static Task LogRejection(object sender, BasicNackEventArgs eventArguments)
    {
        Logger.Error("RabbitMQ hat Ereignisse bis Sequenznummer {DeliveryTag} abgelehnt, mehrere: {Multiple}", eventArguments.DeliveryTag, eventArguments.Multiple);

        return Task.CompletedTask;
    }
}
