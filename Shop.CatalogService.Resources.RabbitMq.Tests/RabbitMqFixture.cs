using Testcontainers.RabbitMq;

namespace Shop.CatalogService.Resources.RabbitMq.Tests;

public sealed class RabbitMqFixture : IAsyncLifetime
{
    private readonly RabbitMqContainer rabbitMqContainer = new RabbitMqBuilder("rabbitmq:4.4-management").Build();

    public string Host
    {
        get
        {
            return rabbitMqContainer.Hostname;
        }
    }

    public string UserName
    {
        get
        {
            return RabbitMqBuilder.DefaultUsername;
        }
    }

    public string Password
    {
        get
        {
            return RabbitMqBuilder.DefaultPassword;
        }
    }

    public int Port
    {
        get
        {
            return rabbitMqContainer.GetMappedPublicPort(5672);
        }
    }

    public Task InitializeAsync()
    {
        return rabbitMqContainer.StartAsync();
    }

    public async Task DisposeAsync()
    {
        await rabbitMqContainer.DisposeAsync();
    }
}
