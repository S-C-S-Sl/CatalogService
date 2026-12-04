namespace CatalogService.Resources.RabbitMq;

public interface IEventIdGenerator
{
    Guid Generate();
}
