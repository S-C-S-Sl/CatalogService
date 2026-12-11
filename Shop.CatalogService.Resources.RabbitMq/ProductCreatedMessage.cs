namespace Shop.CatalogService.Resources.RabbitMq;

/// <summary>Inhalt des Ereignisses "Produkt angelegt", wie er an RabbitMQ gesendet wird.</summary>
/// <param name="ProductId">Eindeutige Id des Produkts.</param>
/// <param name="Name">Name des Produkts.</param>
/// <param name="Price">Preis des Produkts.</param>
public sealed record ProductCreatedMessage(

    Guid ProductId,

    string Name,

    decimal Price);
