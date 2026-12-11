using Microsoft.Extensions.Options;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using RabbitMQ.Client.Exceptions;

namespace Shop.CatalogService.Resources.RabbitMq.Tests;

public sealed class RabbitMqChannelProviderTests
{
    private static readonly ConnectionKey ConsumerKey = new("consumer");

    private readonly IConnectionFactory connectionFactory = Substitute.For<IConnectionFactory>();
    private readonly IChannelSetup publisherSetup = Substitute.For<IChannelSetup>();
    private readonly IChannelSetup consumerSetup = Substitute.For<IChannelSetup>();
    private readonly List<IConnection> openedConnections = [];

    public RabbitMqChannelProviderTests()
    {
        connectionFactory.ClientProvidedName.Returns("CatalogService");
        connectionFactory.CreateConnectionAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(_ => Task.FromResult(CreateOpenConnection()));
        publisherSetup.ConnectionKey.Returns(ConnectionKey.Publisher);
        consumerSetup.ConnectionKey.Returns(ConsumerKey);
    }

    [Fact]
    public async Task AcquireAsync_FirstRequestForKey_OpensConnectionNamedAfterTheKey()
    {
        var expectedConnectionName = "CatalogService-publisher";
        await using var provider = CreateProvider();

        await using var actualLease = await provider.AcquireAsync(ConnectionKey.Publisher);

        await connectionFactory.Received(1).CreateConnectionAsync(expectedConnectionName, Arg.Any<CancellationToken>());
        Assert.NotNull(actualLease.Channel);
    }

    [Fact]
    public async Task AcquireAsync_SameKeyTwice_UsesOneConnectionAndReusesTheChannel()
    {
        await using var provider = CreateProvider();
        var firstLease = await provider.AcquireAsync(ConnectionKey.Publisher);
        var expectedChannel = firstLease.Channel;
        await firstLease.DisposeAsync();

        await using var actualLease = await provider.AcquireAsync(ConnectionKey.Publisher);

        Assert.Same(expectedChannel, actualLease.Channel);
        await connectionFactory.Received(1).CreateConnectionAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task AcquireAsync_DifferentKeys_OpenSeparateConnectionsWithOwnChannels()
    {
        await using var provider = CreateProvider();

        await using var publisherLease = await provider.AcquireAsync(ConnectionKey.Publisher);
        await using var consumerLease = await provider.AcquireAsync(ConsumerKey);

        Assert.Equal(2, openedConnections.Count);
        Assert.NotSame(publisherLease.Channel, consumerLease.Channel);
        await openedConnections[0].Received(1).CreateChannelAsync(Arg.Any<CreateChannelOptions?>(), Arg.Any<CancellationToken>());
        await openedConnections[1].Received(1).CreateChannelAsync(Arg.Any<CreateChannelOptions?>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task AcquireAsync_ChannelIsLeased_GivesAnotherChannelOnTheSameConnection()
    {
        await using var provider = CreateProvider(maxChannelsPerConnection: 2);

        await using var firstLease = await provider.AcquireAsync(ConnectionKey.Publisher);
        await using var secondLease = await provider.AcquireAsync(ConnectionKey.Publisher);

        Assert.NotSame(firstLease.Channel, secondLease.Channel);
        Assert.Single(openedConnections);
    }

    [Fact]
    public async Task AcquireAsync_ChannelLimitIsReached_WaitsUntilAChannelIsReturned()
    {
        await using var provider = CreateProvider(maxChannelsPerConnection: 1);
        var firstLease = await provider.AcquireAsync(ConnectionKey.Publisher);

        var waitingForSecondLease = provider.AcquireAsync(ConnectionKey.Publisher);
        await Task.Delay(TimeSpan.FromMilliseconds(200));
        var wasWaiting = !waitingForSecondLease.IsCompleted;
        await firstLease.DisposeAsync();
        await using var secondLease = await waitingForSecondLease;

        Assert.True(wasWaiting);
        Assert.Same(firstLease.Channel, secondLease.Channel);
    }

    [Fact]
    public async Task AcquireAsync_ChannelLimitIsReachedAndTokenIsCancelled_ThrowsException()
    {
        await using var provider = CreateProvider(maxChannelsPerConnection: 1);
        await using var firstLease = await provider.AcquireAsync(ConnectionKey.Publisher);
        using var cancellationSource = new CancellationTokenSource(TimeSpan.FromMilliseconds(200));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => provider.AcquireAsync(ConnectionKey.Publisher, cancellationSource.Token));
    }

    [Fact]
    public async Task AcquireAsync_ReturnedChannelIsClosed_CreatesNewChannel()
    {
        await using var provider = CreateProvider();
        var firstLease = await provider.AcquireAsync(ConnectionKey.Publisher);
        var closedChannel = firstLease.Channel;
        closedChannel.IsOpen.Returns(false);
        await firstLease.DisposeAsync();

        await using var actualLease = await provider.AcquireAsync(ConnectionKey.Publisher);

        Assert.NotSame(closedChannel, actualLease.Channel);
    }

    [Fact]
    public async Task AcquireAsync_ConnectionLimitIsReached_ThrowsException()
    {
        await using var provider = CreateProvider(maxConnections: 1);
        await using var publisherLease = await provider.AcquireAsync(ConnectionKey.Publisher);

        await Assert.ThrowsAsync<ChannelUnavailableException>(() => provider.AcquireAsync(ConsumerKey));
    }

    [Fact]
    public async Task AcquireAsync_ConnectionCannotBeOpened_FirstCallThrowsAndNextCallFailsFast()
    {
        connectionFactory.CreateConnectionAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).ThrowsAsync(new IOException("Connection refused"));
        await using var provider = CreateProvider();

        await Assert.ThrowsAsync<IOException>(() => provider.AcquireAsync(ConnectionKey.Publisher));
        await Assert.ThrowsAsync<ChannelUnavailableException>(() => provider.AcquireAsync(ConnectionKey.Publisher));

        await connectionFactory.Received(1).CreateConnectionAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task AcquireAsync_KeyHasSetup_RunsOnlyTheSetupOfThatKeyOnTheNewChannel()
    {
        await using var provider = CreateProvider();

        await using var lease = await provider.AcquireAsync(ConnectionKey.Publisher);

        await publisherSetup.Received(1).SetUpAsync(lease.Channel, Arg.Any<CancellationToken>());
        await consumerSetup.DidNotReceive().SetUpAsync(Arg.Any<IChannel>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task AcquireAsync_SetupFails_ThrowsExceptionAndFreesTheSlot()
    {
        publisherSetup.SetUpAsync(Arg.Any<IChannel>(), Arg.Any<CancellationToken>()).ThrowsAsync(new IOException("Setup failed"));
        await using var provider = CreateProvider(maxChannelsPerConnection: 1);

        await Assert.ThrowsAsync<IOException>(() => provider.AcquireAsync(ConnectionKey.Publisher));
        publisherSetup.SetUpAsync(Arg.Any<IChannel>(), Arg.Any<CancellationToken>()).Returns(Task.CompletedTask);

        await using var actualLease = await provider.AcquireAsync(ConnectionKey.Publisher);

        Assert.NotNull(actualLease.Channel);
    }

    [Fact]
    public async Task EnsureEstablishedAsync_KeysWithSetupsAreKnown_OpensTheirConnectionsAndWarmsOneChannelEach()
    {
        await using var provider = CreateProvider();

        await provider.EnsureEstablishedAsync();

        Assert.Equal(2, openedConnections.Count);
        await publisherSetup.Received(1).SetUpAsync(Arg.Any<IChannel>(), Arg.Any<CancellationToken>());
        await consumerSetup.Received(1).SetUpAsync(Arg.Any<IChannel>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task EnsureEstablishedAsync_CalledTwice_OpensOnlyOneConnectionAndChannelPerKey()
    {
        await using var provider = CreateProvider();

        await provider.EnsureEstablishedAsync();
        await provider.EnsureEstablishedAsync();

        await connectionFactory.Received(2).CreateConnectionAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());
        await publisherSetup.Received(1).SetUpAsync(Arg.Any<IChannel>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task EnsureEstablishedAsync_OneKeyCannotConnect_StillEstablishesTheOthersAndTriesAgainNextTime()
    {
        connectionFactory.CreateConnectionAsync("CatalogService-publisher", Arg.Any<CancellationToken>())
            .Returns(
                _ => throw new IOException("Connection refused"),
                _ => Task.FromResult(CreateOpenConnection()));
        await using var provider = CreateProvider();

        await provider.EnsureEstablishedAsync();
        await provider.EnsureEstablishedAsync();

        await using var publisherLease = await provider.AcquireAsync(ConnectionKey.Publisher);
        await using var consumerLease = await provider.AcquireAsync(ConsumerKey);
        Assert.NotNull(publisherLease.Channel);
        Assert.NotNull(consumerLease.Channel);
    }

    [Fact]
    public async Task EnsureEstablishedAsync_ConnectionIsClosed_LeavesRecoveryToTheClient()
    {
        await using var provider = CreateProvider();
        await provider.EnsureEstablishedAsync();
        openedConnections.ForEach(connection => connection.IsOpen.Returns(false));

        await provider.EnsureEstablishedAsync();

        await connectionFactory.Received(2).CreateConnectionAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task DisposeAsync_ConnectionsAreOpen_DisposesAllConnections()
    {
        var provider = CreateProvider();
        await provider.EnsureEstablishedAsync();

        await provider.DisposeAsync();

        foreach (var connection in openedConnections)
        {
            await connection.Received(1).DisposeAsync();
        }
    }

    [Fact]
    public async Task GetStatuses_NothingEstablishedYet_ListsKnownKeysAsNotOpenWithoutFailure()
    {
        await using var provider = CreateProvider();

        var actualStatuses = provider.GetStatuses();

        Assert.Equal(2, actualStatuses.Count);
        Assert.All(actualStatuses, status => Assert.False(status.IsOpen));
        Assert.All(actualStatuses, status => Assert.Null(status.LastFailure));
    }

    [Fact]
    public async Task GetStatuses_ConnectionsAreEstablished_ListsThemAsOpen()
    {
        await using var provider = CreateProvider();
        await provider.EnsureEstablishedAsync();

        var actualStatuses = provider.GetStatuses();

        Assert.All(actualStatuses, status => Assert.True(status.IsOpen));
        Assert.All(actualStatuses, status => Assert.Null(status.LastFailure));
    }

    [Fact]
    public async Task GetStatuses_ConnectionCannotBeOpened_ReportsTheFailureForThatKeyOnly()
    {
        var expectedFailure = new IOException("Connection refused");
        connectionFactory.CreateConnectionAsync("CatalogService-publisher", Arg.Any<CancellationToken>()).ThrowsAsync(expectedFailure);
        await using var provider = CreateProvider();

        await provider.EnsureEstablishedAsync();

        var actualStatuses = provider.GetStatuses();
        var publisherStatus = actualStatuses.Single(status => status.ConnectionKey == ConnectionKey.Publisher);
        var consumerStatus = actualStatuses.Single(status => status.ConnectionKey == ConsumerKey);
        Assert.False(publisherStatus.IsOpen);
        Assert.Same(expectedFailure, publisherStatus.LastFailure);
        Assert.True(consumerStatus.IsOpen);
        Assert.Null(consumerStatus.LastFailure);
    }

    [Fact]
    public async Task GetStatuses_ConnectionRecoversAfterFailure_ClearsTheFailure()
    {
        connectionFactory.CreateConnectionAsync("CatalogService-publisher", Arg.Any<CancellationToken>())
            .Returns(
                _ => throw new IOException("Connection refused"),
                _ => Task.FromResult(CreateOpenConnection()));
        await using var provider = CreateProvider();
        await provider.EnsureEstablishedAsync();

        await provider.EnsureEstablishedAsync();

        var publisherStatus = provider.GetStatuses().Single(status => status.ConnectionKey == ConnectionKey.Publisher);
        Assert.True(publisherStatus.IsOpen);
        Assert.Null(publisherStatus.LastFailure);
    }

    [Fact]
    public async Task GetStatuses_SetupFails_ReportsTheFailureEvenThoughTheConnectionIsOpen()
    {
        publisherSetup.SetUpAsync(Arg.Any<IChannel>(), Arg.Any<CancellationToken>()).ThrowsAsync(new IOException("Setup failed"));
        await using var provider = CreateProvider();

        await provider.EnsureEstablishedAsync();

        var publisherStatus = provider.GetStatuses().Single(status => status.ConnectionKey == ConnectionKey.Publisher);
        Assert.True(publisherStatus.IsOpen);
        Assert.NotNull(publisherStatus.LastFailure);
    }

    [Fact]
    public async Task GetStatuses_BrokerClosedTheConnectionRightAfterOpening_ReportsTheCloseReasonAsFailure()
    {
        var expectedReplyCode = (ushort)530;
        var closedConnection = Substitute.For<IConnection>();
        closedConnection.IsOpen.Returns(false);
        closedConnection.CloseReason.Returns(new ShutdownEventArgs(ShutdownInitiator.Peer, expectedReplyCode, "NOT_ALLOWED - vhost does not exist"));
        connectionFactory.CreateConnectionAsync("CatalogService-publisher", Arg.Any<CancellationToken>()).Returns(closedConnection);
        await using var provider = CreateProvider();

        await provider.EnsureEstablishedAsync();

        var publisherStatus = provider.GetStatuses().Single(status => status.ConnectionKey == ConnectionKey.Publisher);
        Assert.False(publisherStatus.IsOpen);
        var actualFailure = Assert.IsType<OperationInterruptedException>(publisherStatus.LastFailure);
        Assert.Equal(expectedReplyCode, actualFailure.ShutdownReason?.ReplyCode);
    }

    private IConnection CreateOpenConnection()
    {
        var connection = Substitute.For<IConnection>();
        connection.IsOpen.Returns(true);
        connection.CreateChannelAsync(Arg.Any<CreateChannelOptions?>(), Arg.Any<CancellationToken>())
            .Returns(_ => Task.FromResult(CreateOpenChannel()));
        openedConnections.Add(connection);

        return connection;
    }

    private static IChannel CreateOpenChannel()
    {
        var channel = Substitute.For<IChannel>();
        channel.IsOpen.Returns(true);

        return channel;
    }

    private RabbitMqChannelProvider CreateProvider(int maxConnections = 4, int maxChannelsPerConnection = 4)
    {
        var options = Options.Create(new RabbitMqOptions { MaxConnections = maxConnections, MaxChannelsPerConnection = maxChannelsPerConnection });

        return new RabbitMqChannelProvider(connectionFactory, [publisherSetup, consumerSetup], options);
    }
}
