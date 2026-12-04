using RabbitMQ.Client;

namespace CatalogService.Resources.RabbitMq;

public interface IChannelLease : IAsyncDisposable
{
    IChannel Channel { get; }
}
