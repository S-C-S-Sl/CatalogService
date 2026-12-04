using NSubstitute;
using NSubstitute.ExceptionExtensions;
using RabbitMQ.Client;

namespace CatalogService.Resources.RabbitMq.Tests;

public sealed class RabbitMqChannelProviderTests
{
    private readonly IConnectionFactory connectionFactory = Substitute.For<IConnectionFactory>();
    private readonly IConnection connection = Substitute.For<IConnection>();
    private readonly IChannel channel = Substitute.For<IChannel>();
    private readonly IPublishChannelSetup channelSetup = Substitute.For<IPublishChannelSetup>();

    public RabbitMqChannelProviderTests()
    {
        connectionFactory.CreateConnectionAsync(Arg.Any<CancellationToken>()).Returns(connection);
        connection.IsOpen.Returns(true);
        connection.CreateChannelAsync(Arg.Any<CreateChannelOptions?>(), Arg.Any<CancellationToken>()).Returns(channel);
        channel.IsOpen.Returns(true);
    }

    [Fact]
    public async Task AcquireAsync_NothingEstablishedYet_ThrowsException()
    {
        await using var provider = CreateProvider();

        await Assert.ThrowsAsync<ChannelUnavailableException>(() => provider.AcquireAsync());
    }

    [Fact]
    public async Task AcquireAsync_ChannelIsEstablished_ReturnsTheChannel()
    {
        await using var provider = CreateProvider();
        await provider.EnsureEstablishedAsync();

        await using var actualLease = await provider.AcquireAsync();

        Assert.Same(channel, actualLease.Channel);
    }

    [Fact]
    public async Task EnsureEstablishedAsync_ChannelIsCreated_RunsEverySetupOnTheChannel()
    {
        await using var provider = CreateProvider();

        await provider.EnsureEstablishedAsync();

        await channelSetup.Received(1).SetUpAsync(channel, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task EnsureEstablishedAsync_SetupFails_ThrowsExceptionAndProvidesNoChannel()
    {
        channelSetup.SetUpAsync(Arg.Any<IChannel>(), Arg.Any<CancellationToken>()).ThrowsAsync(new IOException("Setup failed"));
        await using var provider = CreateProvider();

        await Assert.ThrowsAsync<IOException>(() => provider.EnsureEstablishedAsync());

        await Assert.ThrowsAsync<ChannelUnavailableException>(() => provider.AcquireAsync());
    }

    [Fact]
    public async Task EnsureEstablishedAsync_CalledTwiceWithOpenChannel_OpensOnlyOneConnectionAndChannel()
    {
        await using var provider = CreateProvider();

        await provider.EnsureEstablishedAsync();
        await provider.EnsureEstablishedAsync();

        await connectionFactory.Received(1).CreateConnectionAsync(Arg.Any<CancellationToken>());
        await connection.Received(1).CreateChannelAsync(Arg.Any<CreateChannelOptions?>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task EnsureEstablishedAsync_ChannelIsClosedButConnectionIsOpen_CreatesNewChannelOnTheSameConnection()
    {
        await using var provider = CreateProvider();
        await provider.EnsureEstablishedAsync();
        channel.IsOpen.Returns(false);
        var newChannel = Substitute.For<IChannel>();
        newChannel.IsOpen.Returns(true);
        connection.CreateChannelAsync(Arg.Any<CreateChannelOptions?>(), Arg.Any<CancellationToken>()).Returns(newChannel);

        await provider.EnsureEstablishedAsync();

        await using var actualLease = await provider.AcquireAsync();
        Assert.Same(newChannel, actualLease.Channel);
        await connectionFactory.Received(1).CreateConnectionAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task EnsureEstablishedAsync_ConnectionIsClosed_LeavesRecoveryToTheClient()
    {
        await using var provider = CreateProvider();
        await provider.EnsureEstablishedAsync();
        connection.IsOpen.Returns(false);
        channel.IsOpen.Returns(false);

        await provider.EnsureEstablishedAsync();

        await connectionFactory.Received(1).CreateConnectionAsync(Arg.Any<CancellationToken>());
        await connection.Received(1).CreateChannelAsync(Arg.Any<CreateChannelOptions?>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task EnsureEstablishedAsync_BrokerIsNotReachable_ThrowsExceptionAndTriesAgainOnNextCall()
    {
        connectionFactory.CreateConnectionAsync(Arg.Any<CancellationToken>())
            .Returns(
                _ => throw new IOException("Connection refused"),
                _ => Task.FromResult(connection));
        await using var provider = CreateProvider();

        await Assert.ThrowsAsync<IOException>(() => provider.EnsureEstablishedAsync());
        await provider.EnsureEstablishedAsync();

        await using var actualLease = await provider.AcquireAsync();
        Assert.Same(channel, actualLease.Channel);
    }

    [Fact]
    public async Task AcquireAsync_ChannelIsLeased_WaitsUntilTheLeaseIsReturned()
    {
        await using var provider = CreateProvider();
        await provider.EnsureEstablishedAsync();
        var firstLease = await provider.AcquireAsync();

        var waitingForSecondLease = provider.AcquireAsync();
        await Task.Delay(TimeSpan.FromMilliseconds(200));
        var wasWaiting = !waitingForSecondLease.IsCompleted;
        await firstLease.DisposeAsync();
        await using var secondLease = await waitingForSecondLease;

        Assert.True(wasWaiting);
        Assert.Same(channel, secondLease.Channel);
    }

    [Fact]
    public async Task AcquireAsync_ChannelWasClosedWhileLeased_ThrowsExceptionAfterTheLeaseIsReturned()
    {
        await using var provider = CreateProvider();
        await provider.EnsureEstablishedAsync();
        var lease = await provider.AcquireAsync();
        channel.IsOpen.Returns(false);

        await lease.DisposeAsync();

        await Assert.ThrowsAsync<ChannelUnavailableException>(() => provider.AcquireAsync());
    }

    private RabbitMqChannelProvider CreateProvider()
    {
        return new RabbitMqChannelProvider(connectionFactory, [channelSetup]);
    }
}
