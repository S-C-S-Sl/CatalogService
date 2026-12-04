using RabbitMQ.Client;

namespace CatalogService.Resources.RabbitMq;

public interface IPublishChannelSetup
{
    Task SetUpAsync(IChannel channel, CancellationToken cancellationToken = default);
}
