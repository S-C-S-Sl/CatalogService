using Microsoft.Extensions.Options;
using RabbitMQ.Client;

namespace CatalogService.Resources.RabbitMq;

public sealed class ExchangeDeclarationSetup(IOptions<RabbitMqOptions> options) : IPublishChannelSetup
{
    public async Task SetUpAsync(IChannel channel, CancellationToken cancellationToken = default)
    {
        await channel.ExchangeDeclareAsync(options.Value.ExchangeName, ExchangeType.Topic, durable: true, cancellationToken: cancellationToken);
    }
}
