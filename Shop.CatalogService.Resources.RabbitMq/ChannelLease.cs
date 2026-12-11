using RabbitMQ.Client;

namespace Shop.CatalogService.Resources.RabbitMq;

internal sealed class ChannelLease(IChannel channel, Func<IChannel, ValueTask> release) : IChannelLease
{
    private int _isReleased;

    public IChannel Channel
    {
        get
        {
            return channel;
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (Interlocked.Exchange(ref _isReleased, 1) == 0)
        {
            await release(channel);
        }
    }
}
