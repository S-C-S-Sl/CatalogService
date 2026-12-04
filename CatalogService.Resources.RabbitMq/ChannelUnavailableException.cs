namespace CatalogService.Resources.RabbitMq;

public sealed class ChannelUnavailableException() : Exception("There is currently no usable channel to RabbitMQ");
