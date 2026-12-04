using RabbitMQ.Client;
using Serilog;

namespace CatalogService.Resources.RabbitMq;

public sealed class RabbitMqChannelProvider(IConnectionFactory connectionFactory, IEnumerable<IPublishChannelSetup> channelSetups)
    : IRabbitMqChannelProvider, IChannelEstablisher, IAsyncDisposable
{
    private static readonly ILogger Logger = Log.ForContext<RabbitMqChannelProvider>();

    private readonly SemaphoreSlim _accessLock = new(1, 1);
    private volatile IConnection? _connection;
    private volatile IChannel? _channel;

    public async Task<IChannelLease> AcquireAsync(CancellationToken cancellationToken = default)
    {
        await _accessLock.WaitAsync(cancellationToken);

        var channel = _channel;

        if (channel is not { IsOpen: true })
        {
            _accessLock.Release();

            throw new ChannelUnavailableException();
        }

        return new ChannelLease(channel, ReleaseAsync);
    }

    public async Task EnsureEstablishedAsync(CancellationToken cancellationToken = default)
    {
        var connection = _connection ?? await OpenConnectionAsync(cancellationToken);

        if (!connection.IsOpen || _channel is { IsOpen: true })
        {
            return;
        }

        var newChannel = await CreateChannelAsync(connection, cancellationToken);
        await ReplaceChannelAsync(newChannel, cancellationToken);
    }

    public async ValueTask DisposeAsync()
    {
        var connection = _connection;

        if (connection is not null)
        {
            await connection.DisposeAsync();
        }

        _accessLock.Dispose();
    }

    private async Task<IConnection> OpenConnectionAsync(CancellationToken cancellationToken)
    {
        var connection = await connectionFactory.CreateConnectionAsync(cancellationToken);
        _connection = connection;
        Logger.Information("Connection to RabbitMQ is open");

        return connection;
    }

    private async Task<IChannel> CreateChannelAsync(IConnection connection, CancellationToken cancellationToken)
    {
        var channelOptions = new CreateChannelOptions(publisherConfirmationsEnabled: true, publisherConfirmationTrackingEnabled: false);
        var channel = await connection.CreateChannelAsync(channelOptions, cancellationToken);

        try
        {
            await SetUpChannelAsync(channel, cancellationToken);
        }
        catch
        {
            await channel.DisposeAsync();
            throw;
        }

        return channel;
    }

    private async Task SetUpChannelAsync(IChannel channel, CancellationToken cancellationToken)
    {
        foreach (var channelSetup in channelSetups)
        {
            await channelSetup.SetUpAsync(channel, cancellationToken);
        }
    }

    private async Task ReplaceChannelAsync(IChannel newChannel, CancellationToken cancellationToken)
    {
        await _accessLock.WaitAsync(cancellationToken);

        IChannel? previousChannel;

        try
        {
            previousChannel = _channel;
            _channel = newChannel;
        }
        finally
        {
            _accessLock.Release();
        }

        Logger.Information("Channel to RabbitMQ is ready");

        if (previousChannel is not null)
        {
            await previousChannel.DisposeAsync();
        }
    }

    private ValueTask ReleaseAsync(IChannel channel)
    {
        if (!channel.IsOpen && ReferenceEquals(_channel, channel))
        {
            _channel = null;
            Logger.Warning("Channel to RabbitMQ was closed and is discarded");
        }

        _accessLock.Release();

        return ValueTask.CompletedTask;
    }
}
