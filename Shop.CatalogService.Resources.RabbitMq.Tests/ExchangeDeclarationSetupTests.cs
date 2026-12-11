using Microsoft.Extensions.Options;
using NSubstitute;
using RabbitMQ.Client;

namespace Shop.CatalogService.Resources.RabbitMq.Tests;

public sealed class ExchangeDeclarationSetupTests
{
    [Fact]
    public async Task SetUpAsync_ChannelIsGiven_DeclaresDurableTopicExchange()
    {
        var expectedExchangeName = "shop";
        var channel = Substitute.For<IChannel>();
        var setup = new ExchangeDeclarationSetup(Options.Create(new RabbitMqOptions { ExchangeName = expectedExchangeName }));

        await setup.SetUpAsync(channel);

        await channel.Received(1).ExchangeDeclareAsync(
            Arg.Is<string>(actualName => actualName == expectedExchangeName),
            Arg.Is<string>(actualType => actualType == ExchangeType.Topic),
            Arg.Is<bool>(isDurable => isDurable),
            Arg.Is<bool>(isAutoDelete => !isAutoDelete),
            Arg.Any<IDictionary<string, object?>?>(),
            Arg.Any<bool>(),
            Arg.Any<bool>(),
            Arg.Any<CancellationToken>());
    }
}
