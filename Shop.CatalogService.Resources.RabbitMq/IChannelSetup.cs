using RabbitMQ.Client;

namespace Shop.CatalogService.Resources.RabbitMq;

public interface IChannelSetup
{
    ConnectionKey ConnectionKey { get; }

    Task SetUpAsync(IChannel channel, CancellationToken cancellationToken = default);
}
