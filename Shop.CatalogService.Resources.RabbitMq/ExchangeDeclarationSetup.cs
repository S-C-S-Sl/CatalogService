using Microsoft.Extensions.Options;
using RabbitMQ.Client;

namespace Shop.CatalogService.Resources.RabbitMq;

public sealed class ExchangeDeclarationSetup(IOptions<RabbitMqOptions> options) : IChannelSetup
{
    public ConnectionKey ConnectionKey
    {
        get
        {
            return ConnectionKey.Publisher;
        }
    }

    public async Task SetUpAsync(IChannel channel, CancellationToken cancellationToken = default)
    {
        await channel.ExchangeDeclareAsync(options.Value.ExchangeName, ExchangeType.Topic, durable: true, cancellationToken: cancellationToken);
    }
}
