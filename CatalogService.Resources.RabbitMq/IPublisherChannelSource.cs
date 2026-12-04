using RabbitMQ.Client;

namespace CatalogService.Resources.RabbitMq;

public interface IPublisherChannelSource
{
    IChannel? Channel { get; }
}
