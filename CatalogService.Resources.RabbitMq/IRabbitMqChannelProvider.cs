namespace CatalogService.Resources.RabbitMq;

public interface IRabbitMqChannelProvider
{
    /// <exception cref="ChannelUnavailableException">Es besteht noch oder gerade keine Verbindung zu RabbitMQ.</exception>
    Task<IChannelLease> AcquireAsync(CancellationToken cancellationToken = default);
}
