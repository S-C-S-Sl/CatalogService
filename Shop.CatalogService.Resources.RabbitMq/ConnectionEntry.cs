using RabbitMQ.Client;

namespace Shop.CatalogService.Resources.RabbitMq;

internal sealed class ConnectionEntry(int maxChannelsPerConnection)
{
    private readonly object _gate = new();
    private readonly HashSet<IChannel> _channels = [];
    private readonly Stack<IChannel> _freeChannels = new();
    private IConnection? _connection;
    private Exception? _lastFailure;

    public SemaphoreSlim ConnectionLock { get; } = new(1, 1);

    public SemaphoreSlim ChannelSlots { get; } = new(maxChannelsPerConnection, maxChannelsPerConnection);

    public IConnection? Connection
    {
        get
        {
            return Volatile.Read(ref _connection);
        }
        set
        {
            Volatile.Write(ref _connection, value);
        }
    }

    public Exception? LastFailure
    {
        get
        {
            return Volatile.Read(ref _lastFailure);
        }
        set
        {
            Volatile.Write(ref _lastFailure, value);
        }
    }

    public int ChannelCount
    {
        get
        {
            lock (_gate)
            {
                return _channels.Count;
            }
        }
    }

    public IChannel? TakeOpenFreeChannel()
    {
        lock (_gate)
        {
            while (_freeChannels.TryPop(out var channel))
            {
                if (channel.IsOpen)
                {
                    return channel;
                }

                _channels.Remove(channel);
            }

            return null;
        }
    }

    public void Add(IChannel channel)
    {
        lock (_gate)
        {
            _channels.Add(channel);
        }
    }

    public void AddFree(IChannel channel)
    {
        lock (_gate)
        {
            _channels.Add(channel);
            _freeChannels.Push(channel);
        }
    }

    public void Return(IChannel channel)
    {
        lock (_gate)
        {
            if (channel.IsOpen)
            {
                _freeChannels.Push(channel);
            }
            else
            {
                _channels.Remove(channel);
            }
        }
    }
}
