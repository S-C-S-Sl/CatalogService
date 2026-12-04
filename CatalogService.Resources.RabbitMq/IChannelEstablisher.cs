namespace CatalogService.Resources.RabbitMq;

public interface IChannelEstablisher
{
    Task EnsureEstablishedAsync(CancellationToken cancellationToken = default);
}
