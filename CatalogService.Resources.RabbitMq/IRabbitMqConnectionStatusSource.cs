namespace CatalogService.Resources.RabbitMq;

public interface IRabbitMqConnectionStatusSource
{
    IReadOnlyList<ConnectionStatus> GetStatuses();
}
