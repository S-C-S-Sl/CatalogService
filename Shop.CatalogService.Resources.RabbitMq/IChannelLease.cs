using RabbitMQ.Client;

namespace Shop.CatalogService.Resources.RabbitMq;

public interface IChannelLease : IAsyncDisposable
{
    IChannel Channel { get; }
}
