using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.Client.Exceptions;
using Serilog;

namespace Shop.CatalogService.Resources.RabbitMq;

public sealed class RabbitMqChannelProvider(
    IConnectionFactory connectionFactory,
    IEnumerable<IChannelSetup> channelSetups,
    IOptions<RabbitMqOptions> options) : IRabbitMqChannelProvider, IRabbitMqConnectionStatusSource, IChannelEstablisher, IAsyncDisposable
{
    private static readonly ILogger Logger = Log.ForContext<RabbitMqChannelProvider>();

    private readonly object _entriesGate = new();
    private readonly Dictionary<ConnectionKey, ConnectionEntry> _entries = [];

    public async Task<IChannelLease> AcquireAsync(ConnectionKey connectionKey, CancellationToken cancellationToken = default)
    {
        var (entry, isNewEntry) = GetOrCreateEntry(connectionKey);

        if (isNewEntry)
        {
            await EnsureConnectionRecordingFailureAsync(connectionKey, entry, cancellationToken);
        }

        var connection = entry.Connection;

        if (connection is not { IsOpen: true })
        {
            throw new ChannelUnavailableException($"There is currently no open connection '{connectionKey.Name}' to RabbitMQ");
        }

        await entry.ChannelSlots.WaitAsync(cancellationToken);

        try
        {
            var channel = await TakeOrCreateChannelAsync(connectionKey, entry, connection, cancellationToken);

            return new ChannelLease(channel, leasedChannel => ReleaseAsync(entry, leasedChannel));
        }
        catch
        {
            entry.ChannelSlots.Release();
            throw;
        }
    }

    public async Task EnsureEstablishedAsync(CancellationToken cancellationToken = default)
    {
        foreach (var connectionKey in FindKnownConnectionKeys())
        {
            await TryEnsureEstablishedAsync(connectionKey, cancellationToken);
        }
    }

    public IReadOnlyList<ConnectionStatus> GetStatuses()
    {
        lock (_entriesGate)
        {
            return FindKnownConnectionKeysLocked()
                .Select(CreateStatus)
                .ToList();
        }
    }

    public async ValueTask DisposeAsync()
    {
        foreach (var entry in SnapshotEntries())
        {
            var connection = entry.Connection;

            if (connection is not null)
            {
                await connection.DisposeAsync();
            }
        }
    }

    private (ConnectionEntry Entry, bool IsNewEntry) GetOrCreateEntry(ConnectionKey connectionKey)
    {
        lock (_entriesGate)
        {
            if (_entries.TryGetValue(connectionKey, out var existingEntry))
            {
                return (existingEntry, false);
            }

            if (_entries.Count >= options.Value.MaxConnections)
            {
                throw new ChannelUnavailableException($"The limit of {options.Value.MaxConnections} connections to RabbitMQ is reached");
            }

            var newEntry = new ConnectionEntry(options.Value.MaxChannelsPerConnection);
            _entries.Add(connectionKey, newEntry);

            return (newEntry, true);
        }
    }

    private IReadOnlyList<ConnectionKey> FindKnownConnectionKeys()
    {
        lock (_entriesGate)
        {
            return FindKnownConnectionKeysLocked();
        }
    }

    private List<ConnectionKey> FindKnownConnectionKeysLocked()
    {
        return channelSetups
            .Select(channelSetup => channelSetup.ConnectionKey)
            .Concat(_entries.Keys)
            .Distinct()
            .ToList();
    }

    private ConnectionStatus CreateStatus(ConnectionKey connectionKey)
    {
        if (!_entries.TryGetValue(connectionKey, out var entry))
        {
            return new ConnectionStatus(connectionKey, false, null);
        }

        var connection = entry.Connection;
        var isOpen = connection is { IsOpen: true };
        var failure = entry.LastFailure ?? (isOpen ? null : CreateFailureFromCloseReason(connection));

        return new ConnectionStatus(connectionKey, isOpen, failure);
    }

    private static Exception? CreateFailureFromCloseReason(IConnection? connection)
    {
        var closeReason = connection?.CloseReason;

        return closeReason is null ? null : new OperationInterruptedException(closeReason);
    }

    private IReadOnlyList<ConnectionEntry> SnapshotEntries()
    {
        lock (_entriesGate)
        {
            return _entries.Values.ToList();
        }
    }

    private async Task TryEnsureEstablishedAsync(ConnectionKey connectionKey, CancellationToken cancellationToken)
    {
        try
        {
            var (entry, _) = GetOrCreateEntry(connectionKey);
            await EnsureConnectionAsync(connectionKey, entry, cancellationToken);
            await EnsureChannelExistsAsync(connectionKey, entry, cancellationToken);
            entry.LastFailure = null;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            RecordFailure(connectionKey, exception);
            Logger.Warning(exception, "Connection '{ConnectionName}' to RabbitMQ is not ready", connectionKey.Name);
        }
    }

    private async Task EnsureConnectionRecordingFailureAsync(ConnectionKey connectionKey, ConnectionEntry entry, CancellationToken cancellationToken)
    {
        try
        {
            await EnsureConnectionAsync(connectionKey, entry, cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            entry.LastFailure = exception;
            throw;
        }
    }

    private void RecordFailure(ConnectionKey connectionKey, Exception exception)
    {
        lock (_entriesGate)
        {
            if (_entries.TryGetValue(connectionKey, out var entry))
            {
                entry.LastFailure = exception;
            }
        }
    }

    private async Task EnsureConnectionAsync(ConnectionKey connectionKey, ConnectionEntry entry, CancellationToken cancellationToken)
    {
        await entry.ConnectionLock.WaitAsync(cancellationToken);

        try
        {
            if (entry.Connection is null)
            {
                entry.Connection = await connectionFactory.CreateConnectionAsync(CreateConnectionName(connectionKey), cancellationToken);
                Logger.Information("Connection '{ConnectionName}' to RabbitMQ is open", connectionKey.Name);
            }
        }
        finally
        {
            entry.ConnectionLock.Release();
        }
    }

    private async Task EnsureChannelExistsAsync(ConnectionKey connectionKey, ConnectionEntry entry, CancellationToken cancellationToken)
    {
        var connection = entry.Connection;

        if (connection is not { IsOpen: true } || entry.ChannelCount > 0)
        {
            return;
        }

        var channel = await CreateChannelAsync(connectionKey, connection, cancellationToken);
        entry.AddFree(channel);
    }

    private async Task<IChannel> TakeOrCreateChannelAsync(ConnectionKey connectionKey, ConnectionEntry entry, IConnection connection, CancellationToken cancellationToken)
    {
        var freeChannel = entry.TakeOpenFreeChannel();

        if (freeChannel is not null)
        {
            return freeChannel;
        }

        var newChannel = await CreateChannelAsync(connectionKey, connection, cancellationToken);
        entry.Add(newChannel);

        return newChannel;
    }

    private async Task<IChannel> CreateChannelAsync(ConnectionKey connectionKey, IConnection connection, CancellationToken cancellationToken)
    {
        var channelOptions = new CreateChannelOptions(publisherConfirmationsEnabled: true, publisherConfirmationTrackingEnabled: false);
        var channel = await connection.CreateChannelAsync(channelOptions, cancellationToken);

        try
        {
            await SetUpChannelAsync(connectionKey, channel, cancellationToken);
        }
        catch
        {
            await channel.DisposeAsync();
            throw;
        }

        return channel;
    }

    private async Task SetUpChannelAsync(ConnectionKey connectionKey, IChannel channel, CancellationToken cancellationToken)
    {
        foreach (var channelSetup in channelSetups.Where(setup => setup.ConnectionKey == connectionKey))
        {
            await channelSetup.SetUpAsync(channel, cancellationToken);
        }
    }

    private string CreateConnectionName(ConnectionKey connectionKey)
    {
        return $"{connectionFactory.ClientProvidedName}-{connectionKey.Name}";
    }

    private static ValueTask ReleaseAsync(ConnectionEntry entry, IChannel channel)
    {
        entry.Return(channel);
        entry.ChannelSlots.Release();

        return ValueTask.CompletedTask;
    }
}
