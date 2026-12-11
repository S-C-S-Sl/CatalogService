namespace Shop.CatalogService.Resources.RabbitMq;

public sealed record ConnectionStatus(

    ConnectionKey ConnectionKey,

    bool IsOpen,

    Exception? LastFailure);
