namespace Shop.CatalogService.Resources.RabbitMq;

public readonly record struct ConnectionKey(

    string Name)
{
    public static ConnectionKey Publisher { get; } = new("publisher");
}
