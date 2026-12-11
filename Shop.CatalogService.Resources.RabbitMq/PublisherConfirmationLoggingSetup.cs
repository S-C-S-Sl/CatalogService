using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using Serilog;

namespace Shop.CatalogService.Resources.RabbitMq;

public sealed class PublisherConfirmationLoggingSetup : IChannelSetup
{
    private static readonly ILogger Logger = Log.ForContext<PublisherConfirmationLoggingSetup>();

    public ConnectionKey ConnectionKey
    {
        get
        {
            return ConnectionKey.Publisher;
        }
    }

    public Task SetUpAsync(IChannel channel, CancellationToken cancellationToken = default)
    {
        channel.BasicAcksAsync += LogConfirmation;
        channel.BasicNacksAsync += LogRejection;

        return Task.CompletedTask;
    }

    private static Task LogConfirmation(object sender, BasicAckEventArgs eventArguments)
    {
        Logger.Debug("RabbitMQ confirmed events up to delivery tag {DeliveryTag}", eventArguments.DeliveryTag);

        return Task.CompletedTask;
    }

    private static Task LogRejection(object sender, BasicNackEventArgs eventArguments)
    {
        Logger.Error("RabbitMQ rejected events up to delivery tag {DeliveryTag}, multiple: {Multiple}", eventArguments.DeliveryTag, eventArguments.Multiple);

        return Task.CompletedTask;
    }
}
