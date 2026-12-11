using System.ComponentModel.DataAnnotations;

namespace Shop.CatalogService.Resources.RabbitMq;

public sealed class RabbitMqOptions
{
    public const string SectionName = "RabbitMq";

    [Required]
    public string Host { get; set; } = string.Empty;

    [Range(1, 65535)]
    public int Port { get; set; } = 5672;

    [Required]
    public string VirtualHost { get; set; } = "/";

    [Required]
    public string UserName { get; set; } = string.Empty;

    [Required]
    public string Password { get; set; } = string.Empty;

    [Range(1, 60)]
    public int ConnectionTimeoutSeconds { get; set; } = 5;

    [Required]
    public string ExchangeName { get; set; } = "shop";

    [Range(1, 60)]
    public int ConnectionRetryDelaySeconds { get; set; } = 5;

    [Range(1, 60)]
    public int PublishTimeoutSeconds { get; set; } = 5;

    [Range(1, 50)]
    public int MaxConnections { get; set; } = 4;

    [Range(1, 50)]
    public int MaxChannelsPerConnection { get; set; } = 4;
}
