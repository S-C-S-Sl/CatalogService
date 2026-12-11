namespace Shop.CatalogService.Resources.RabbitMq;

public interface IRabbitMqChannelProvider
{
    /// <exception cref="ChannelUnavailableException">Es besteht keine nutzbare Verbindung, oder eine Obergrenze ist erreicht.</exception>
    Task<IChannelLease> AcquireAsync(ConnectionKey connectionKey, CancellationToken cancellationToken = default);
}
