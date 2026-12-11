using Microsoft.Extensions.Options;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace Shop.CatalogService.Resources.RabbitMq.Tests;

public sealed class ChannelProviderBackgroundServiceTests
{
    private readonly IChannelEstablisher channelEstablisher = Substitute.For<IChannelEstablisher>();

    [Fact]
    public async Task StartAsync_EstablishingFailsAtFirst_TriesAgainAfterTheCheckInterval()
    {
        channelEstablisher.EnsureEstablishedAsync(Arg.Any<CancellationToken>())
            .Returns(
                _ => throw new IOException("Connection refused"),
                _ => Task.CompletedTask);
        var options = Options.Create(new RabbitMqOptions { ConnectionRetryDelaySeconds = 1 });
        var backgroundService = new ChannelProviderBackgroundService(channelEstablisher, options);

        await backgroundService.StartAsync(CancellationToken.None);
        await Task.Delay(TimeSpan.FromMilliseconds(1500));
        await backgroundService.StopAsync(CancellationToken.None);

        await channelEstablisher.Received(2).EnsureEstablishedAsync(Arg.Any<CancellationToken>());
    }
}
