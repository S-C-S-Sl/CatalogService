namespace Shop.CatalogService.Resources.RabbitMq;

public sealed class GuidEventIdGenerator : IEventIdGenerator
{
    public Guid Generate()
    {
        return Guid.NewGuid();
    }
}
