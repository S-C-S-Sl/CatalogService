using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Serilog;

namespace Shop.CatalogService.Resources.RabbitMq;

public sealed class ChannelProviderBackgroundService(IChannelEstablisher channelEstablisher, IOptions<RabbitMqOptions> options)
    : BackgroundService
{
    private static readonly ILogger Logger = Log.ForContext<ChannelProviderBackgroundService>();

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var checkInterval = TimeSpan.FromSeconds(options.Value.ConnectionRetryDelaySeconds);

        while (!stoppingToken.IsCancellationRequested)
        {
            await TryEnsureEstablishedAsync(stoppingToken);
            await Task.Delay(checkInterval, stoppingToken);
        }
    }

    private async Task TryEnsureEstablishedAsync(CancellationToken cancellationToken)
    {
        try
        {
            await channelEstablisher.EnsureEstablishedAsync(cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            Logger.Warning(exception, "RabbitMQ is not ready, the next attempt follows after the check interval");
        }
    }
}
