namespace Shop.CatalogService.Resources.RabbitMq;

public sealed class ChannelUnavailableException(string message) : Exception(message);
